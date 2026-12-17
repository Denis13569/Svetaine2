const base = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '');

export class ApiError extends Error {
  constructor(public readonly status: number, message: string) {
    super(message);
    this.name = 'ApiError';
  }
}

function getMessage(data: unknown, status: number): string {
  if (typeof data === 'object' && data !== null) {
    const obj = data as Record<string, unknown>;
    if (typeof obj.message === 'string') return obj.message;
    if (typeof obj.title === 'string') return obj.title;
    if (typeof obj.errors === 'object' && obj.errors !== null) {
      const first = Object.values(obj.errors as Record<string, string[]>)[0];
      if (first?.length) return first[0];
    }
  }
  if (status === 401) return 'Sesija nebegalioja. Prisijunkite iš naujo.';
  if (status === 403) return 'Neturite teisių atlikti šį veiksmą.';
  if (status === 404) return 'Ieškomas įrašas nerastas.';
  if (status === 409) return 'Operacija negalima dėl susijusių duomenų arba konflikto.';
  return `Užklausa nepavyko (HTTP ${status}).`;
}

export async function readResponse<T>(response: Response): Promise<T> {
  const raw = await response.text();
  let body: unknown = undefined;
  if (raw) {
    try { body = JSON.parse(raw); } catch { body = raw; }
  }
  if (!response.ok) throw new ApiError(response.status, getMessage(body, response.status));
  return body as T;
}

export async function guestRequest<T>(path: string, method: string, body?: unknown): Promise<T> {
  try {
    const response = await fetch(base + path, {
      method,
      headers: body === undefined ? {} : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body)
    });
    return await readResponse<T>(response);
  } catch (error) {
    if (error instanceof ApiError) throw error;
    throw new Error('Nepavyko pasiekti serverio. Ar paleistas C# API?');
  }
}

export function endpoint(path: string) { return base + path; }

export function queryString(params: Record<string, string | number | undefined>): string {
  const q = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && String(value).trim() !== '') q.set(key, String(value));
  }
  return q.toString() ? `?${q.toString()}` : '';
}
