import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react';
import { ApiError, endpoint, guestRequest, readResponse } from '../api';
import type { AuthTokens, Profile, Role } from '../types';

const storageKey = 'windguard.session.v1';
function loadTokens(): AuthTokens | null {
  try {
    const json = sessionStorage.getItem(storageKey);
    return json ? JSON.parse(json) as AuthTokens : null;
  } catch { return null; }
}

interface AuthContextType {
  tokens: AuthTokens | null; profile: Profile | null; loading: boolean; role: Role | null;
  signIn(email: string, password: string): Promise<void>;
  signUp(displayName: string, email: string, password: string): Promise<void>;
  signOut(): Promise<void>;
  request<T>(path: string, options?: { method?: string; body?: unknown }): Promise<T>;
}
const AuthContext = createContext<AuthContextType | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [tokens, setTokens] = useState<AuthTokens | null>(loadTokens);
  const [profile, setProfile] = useState<Profile | null>(null);
  const [loading, setLoading] = useState(true);
  const tokenRef = useRef(tokens);
  const renewRef = useRef<Promise<AuthTokens> | null>(null);

  const save = useCallback((value: AuthTokens | null) => {
    tokenRef.current = value;
    setTokens(value);
    if (value) sessionStorage.setItem(storageKey, JSON.stringify(value));
    else { sessionStorage.removeItem(storageKey); setProfile(null); }
  }, []);

  const renew = useCallback(async (): Promise<AuthTokens> => {
    if (renewRef.current) return renewRef.current;
    const token = tokenRef.current?.refreshToken;
    if (!token) throw new ApiError(401, 'Nėra atnaujinimo žetono.');
    const promise = guestRequest<AuthTokens>('/api/auth/refresh', 'POST', { refreshToken: token })
      .then(next => { save(next); return next; })
      .catch(error => { save(null); throw error; })
      .finally(() => { renewRef.current = null; });
    renewRef.current = promise;
    return promise;
  }, [save]);

  const request = useCallback(async <T,>(path: string, options: { method?: string; body?: unknown } = {}): Promise<T> => {
    const send = async (token: string) => fetch(endpoint(path), {
      method: options.method ?? 'GET',
      headers: {
        Authorization: `Bearer ${token}`,
        ...(options.body === undefined ? {} : { 'Content-Type': 'application/json' })
      },
      body: options.body === undefined ? undefined : JSON.stringify(options.body)
    });
    const first = tokenRef.current?.accessToken;
    if (!first) throw new ApiError(401, 'Prisijunkite, kad galėtumėte tęsti.');
    let response: Response;
    try {
      response = await send(first);
      if (response.status === 401) {
        const updated = await renew();
        response = await send(updated.accessToken);
        if (response.status === 401) save(null);
      }
      return await readResponse<T>(response);
    } catch (error) {
      if (error instanceof ApiError) throw error;
      throw new Error('Nepavyko pasiekti serverio. Patikrinkite C# API.');
    }
  }, [renew, save]);

  const fillProfile = useCallback(async () => {
    const me = await request<Profile>('/api/auth/me');
    setProfile(me);
  }, [request]);

  useEffect(() => {
    let active = true;
    if (!tokenRef.current) { setLoading(false); return; }
    request<Profile>('/api/auth/me')
      .then(value => { if (active) setProfile(value); })
      .catch(() => { if (active) save(null); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [request, save]);

  const signIn = useCallback(async (email: string, password: string) => {
    const next = await guestRequest<AuthTokens>('/api/auth/login', 'POST', { email, password });
    save(next);
    await fillProfile();
  }, [save, fillProfile]);

  const signUp = useCallback(async (displayName: string, email: string, password: string) => {
    const next = await guestRequest<AuthTokens>('/api/auth/register', 'POST', { displayName, email, password });
    save(next);
    await fillProfile();
  }, [save, fillProfile]);

  const signOut = useCallback(async () => {
    try { if (tokenRef.current) await request<void>('/api/auth/logout', { method: 'POST' }); }
    catch { /* Local session is always cleared. */ }
    finally { save(null); }
  }, [request, save]);

  return <AuthContext.Provider value={{
    tokens, profile, loading, role: profile?.role ?? tokens?.role ?? null,
    signIn, signUp, signOut, request
  }}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth turi būti naudojamas po AuthProvider');
  return context;
}
