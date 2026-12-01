import { useCallback, useEffect, useState } from 'react';
import { Activity, ArrowRight, CheckCircle2, MapPinned, ShieldAlert, Wind } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthProvider';
import { ErrorPanel, Loading, PageHeader, StatusChip } from '../components/UI';
import type { Paged, Park, ParkSummary } from '../types';

export function DashboardPage() {
  const { request, profile } = useAuth();
  const [parks, setParks] = useState<Park[]>([]);
  const [summaries, setSummaries] = useState<ParkSummary[]>([]);
  const [busy, setBusy] = useState(true);
  const [error, setError] = useState('');
  const load = useCallback(async () => {
    setBusy(true); setError('');
    try {
      const first = await request<Paged<Park>>('/api/parks?page=1&pageSize=100');
      const all = [...first.items];
      for (let page = 2; page <= first.totalPages; page++) {
        const next = await request<Paged<Park>>(`/api/parks?page=${page}&pageSize=100`);
        all.push(...next.items);
      }
      setParks(all);
      const results = await Promise.allSettled(all.map(p => request<ParkSummary>(`/api/parks/${p.id}/summary`)));
      setSummaries(results.flatMap(result => result.status === 'fulfilled' ? [result.value] : []));
    } catch (reason) { setError(reason instanceof Error ? reason.message : 'Nepavyko įkelti.'); }
    finally { setBusy(false); }
  }, [request]);
  useEffect(() => { void load(); }, [load]);
  const total = (key: 'totalTurbines' | 'operatingTurbines' | 'activeFaults' | 'criticalFaults') =>
    summaries.reduce((sum, item) => sum + item[key], 0);
  const items = [
    { title: 'Vėjo parkai', value: parks.length, icon: MapPinned, note: 'Jums pasiekiami parkai', type: 'teal' },
    { title: 'Jėgainės', value: total('totalTurbines'), icon: Wind, note: 'Iš viso parkuose', type: 'blue' },
    { title: 'Veikiančios', value: total('operatingTurbines'), icon: CheckCircle2, note: 'Eksploatuojamos', type: 'green' },
    { title: 'Aktyvūs gedimai', value: total('activeFaults'), icon: ShieldAlert, note: 'Reikalauja dėmesio', type: 'orange' }
  ];
  return <div className="page">
    <PageHeader kicker="DARBO ERDVĖ / APŽVALGA" title={`Sveiki, ${profile?.displayName?.split(' ')[0] || 'naudotojau'}!`}
      text="Svarbiausi rodikliai ir informacija apie jūsų vėjo parkų būklę." />
    {error && <ErrorPanel error={error} retry={() => void load()} />}
    {busy ? <Loading /> : <div className="dashboard-stack">
      <div className="stats-grid">
        {items.map(({ title, value, icon: Icon, note, type }) => <article className="stat-card" key={title}>
          <div className={`stat-icon stat-icon--${type}`}><Icon size={22} /></div>
          <p>{title}</p><strong>{value}</strong><span>{note}</span>
        </article>)}
      </div>
      <section className="dashboard-banner">
        <div><p className="eyebrow eyebrow--light">VĖJO PARKŲ KONTROLĖ</p>
          <strong>Vieninga priežiūra.<br />Geriau valdomi sprendimai.</strong>
          <p>Matykite svarbiausią techninę informaciją be papildomų sistemų.</p>
        </div>
        <img src="/wind-farm.svg" alt="Vėjo jėgainių parko peizažas" />
      </section>
      <div className="dashboard-grid">
        <section className="panel">
          <div className="panel__heading"><div><p className="eyebrow">PARKŲ PORTFELIS</p><h2>Parkų apžvalga</h2></div><Link className="text-link" to="/parks">Visi parkai <ArrowRight size={16} /></Link></div>
          {parks.length === 0 ? <div className="empty-simple">Dar neturite jums priskirtų parkų. Susisiekite su administratoriumi.</div> :
            <div className="dashboard-park-list">{parks.slice(0, 5).map(park => <Link className="dashboard-park" key={park.id} to={`/parks/${park.id}/turbines`}>
              <span className="park-avatar"><Wind size={20} /></span><span className="dashboard-park__name"><strong>{park.name}</strong><small>{park.location}</small></span>
              <StatusChip value={park.status} /><ArrowRight size={17} />
            </Link>)}</div>}
        </section>
        <section className="panel insights-panel">
          <div className="panel__heading"><div><p className="eyebrow">VEIKLOS SIGNALAI</p><h2>Techninė būklė</h2></div><Activity size={21} /></div>
          <div className="insight-number">{total('criticalFaults')}<span>kritiniai gedimai</span></div>
          <p className="muted">Kritinių aktyvių gedimų skaičius visuose jums priskirtuose parkuose.</p>
          <div className="insight-visual" aria-hidden="true">
            <div><span className="insight-bar insight-bar--one" /></div><div><span className="insight-bar insight-bar--two" /></div><div><span className="insight-bar insight-bar--three" /></div>
            <div><span className="insight-bar insight-bar--four" /></div><div><span className="insight-bar insight-bar--five" /></div><div><span className="insight-bar insight-bar--six" /></div>
          </div>
          <Link className="btn btn--outline btn--wide" to="/parks">Peržiūrėti parkus <ArrowRight size={16} /></Link>
        </section>
      </div>
      <div className="info-strip"><ShieldAlert size={20} /><div><strong>Duomenys atnaujinami iš tikros REST API</strong><p>Šis skydelis naudoja parkų sąrašą ir kiekvieno parko statistikos metodą. Jėgainių duomenys nėra imituojami.</p></div></div>
    </div>}
  </div>;
}
