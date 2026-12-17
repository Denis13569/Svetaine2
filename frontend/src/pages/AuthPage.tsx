import { useState, type FormEvent } from 'react';
import { ArrowRight, CheckCircle2, Eye, EyeOff, LockKeyhole, Mail, ShieldCheck, Wind } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../auth/AuthProvider';

export function AuthPage() {
  const { signIn, signUp } = useAuth();
  const navigate = useNavigate();
  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [displayName, setDisplayName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [show, setShow] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function submit(event: FormEvent) {
    event.preventDefault();
    setError('');
    if (mode === 'register' && password.length < 12) { setError('Slaptažodis turi būti bent 12 simbolių.'); return; }
    setBusy(true);
    try {
      if (mode === 'login') await signIn(email, password);
      else await signUp(displayName, email, password);
      navigate('/', { replace: true });
    } catch (reason) { setError(reason instanceof Error ? reason.message : 'Nepavyko prisijungti.'); }
    finally { setBusy(false); }
  }
  return <div className="auth-page">
    <section className="auth-showcase">
      <div className="auth-showcase__top">
        <span className="auth-logo"><Wind size={25} /> WindGuard</span>
        <span className="auth-showcase__tag">ENERGIJOS VALDYMO PLATFORMA</span>
      </div>
      <div className="auth-showcase__copy">
        <span className="eyebrow eyebrow--light">VĖJO PARKŲ EKSPLOATAVIMAS</span>
        <h1>Aiškus vaizdas.<br /><em>Patikima energija.</em></h1>
        <p>Vienoje vietoje valdykite vėjo parkus, jėgaines ir techninius gedimus. Priimkite sprendimus remdamiesi aktualiais duomenimis.</p>
      </div>
      <img className="auth-showcase__image" src="/wind-farm.svg" alt="Stilizuotas vėjo jėgainių parkas kalvose" />
      <div className="auth-showcase__bottom">
        <span><CheckCircle2 size={17} /> Centralizuoti duomenys</span>
        <span><CheckCircle2 size={17} /> Saugi prieiga</span>
        <span><CheckCircle2 size={17} /> Gedimų priežiūra</span>
      </div>
    </section>
    <section className="auth-form-side">
      <div className="auth-form-wrap">
        <div className="auth-welcome-icon"><ShieldCheck size={27} /></div>
        <p className="eyebrow">SVEIKI ATVYKĘ</p>
        <h2>{mode === 'login' ? 'Prisijunkite prie sistemos' : 'Sukurkite paskyrą'}</h2>
        <p className="auth-subtitle">{mode === 'login' ? 'Įveskite savo prisijungimo duomenis ir tęskite darbą.' : 'Nauja paskyra pradžioje turi techniko rolę. Prieigą prie parko suteikia administratorius.'}</p>
        <div className="auth-switch" role="group" aria-label="Prisijungimo veiksmas">
          <button type="button" className={mode === 'login' ? 'active' : ''} onClick={() => { setMode('login'); setError(''); }}>Prisijungti</button>
          <button type="button" className={mode === 'register' ? 'active' : ''} onClick={() => { setMode('register'); setError(''); }}>Registruotis</button>
        </div>
        <form onSubmit={submit} className="auth-form">
          {mode === 'register' && <label className="field"><span>Vardas ir pavardė</span><input value={displayName} required minLength={2} maxLength={120} onChange={e => setDisplayName(e.target.value)} placeholder="Vardas Pavardė" autoComplete="name" /></label>}
          <label className="field"><span>El. pašto adresas</span>
            <div className="input-icon"><Mail size={18} /><input type="email" required value={email} onChange={e => setEmail(e.target.value)} placeholder="vardas@imone.lt" autoComplete="email" /></div>
          </label>
          <label className="field"><span>Slaptažodis</span>
            <div className="input-icon"><LockKeyhole size={18} /><input type={show ? 'text' : 'password'} required minLength={mode === 'register' ? 12 : undefined}
              value={password} onChange={e => setPassword(e.target.value)} placeholder={mode === 'register' ? 'Bent 12 simbolių' : 'Įveskite slaptažodį'}
              autoComplete={mode === 'register' ? 'new-password' : 'current-password'} />
              <button type="button" className="icon-btn visibility-btn" onClick={() => setShow(!show)} aria-label={show ? 'Slėpti slaptažodį' : 'Rodyti slaptažodį'}>{show ? <EyeOff size={17} /> : <Eye size={17} />}</button>
            </div>
          </label>
          {error && <div className="auth-error" role="alert">{error}</div>}
          <button className="btn btn--primary btn--wide" disabled={busy} type="submit">{busy ? 'Tikrinama...' : mode === 'login' ? 'Prisijungti' : 'Registruotis'} <ArrowRight size={18} /></button>
        </form>
        <p className="auth-privacy">Jūsų duomenys pasiekiami tik pagal suteiktą naudotojo rolę ir parko priskyrimą.</p>
      </div>
      <div className="auth-footer">© {new Date().getFullYear()} WindGuard · Vėjo jėgainių parkų informacinė sistema</div>
    </section>
  </div>;
}
