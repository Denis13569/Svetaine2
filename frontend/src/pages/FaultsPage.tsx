import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { ArrowLeft, ClipboardList, Pencil, Plus, Search, Trash2, UserRoundPlus } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { useAuth } from '../auth/AuthProvider';
import { queryString } from '../api';
import { useToast } from '../components/ToastProvider';
import { ConfirmDialog, Empty, ErrorPanel, Field, Loading, Modal, PageHeader, Pagination, StatusChip } from '../components/UI';
import type { Fault, Paged, Park, Turbine, UserListItem } from '../types';

type FaultForm = Pick<Fault, 'title' | 'description' | 'status' | 'priority'>;
const blank: FaultForm = { title: '', description: '', status: 'new', priority: 'medium' };
const priorities: { value: Fault['priority']; title: string }[] = [
  { value: 'low', title: 'Žemas' }, { value: 'medium', title: 'Vidutinis' },
  { value: 'high', title: 'Aukštas' }, { value: 'critical', title: 'Kritinis' }
];

export function FaultsPage() {
  const { parkId: pk, turbineId: tk } = useParams();
  const parkId = Number(pk), turbineId = Number(tk);
  const { request, role, profile } = useAuth();
  const toast = useToast();
  const [park, setPark] = useState<Park | null>(null);
  const [turbine, setTurbine] = useState<Turbine | null>(null);
  const [result, setResult] = useState<Paged<Fault> | null>(null);
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [priority, setPriority] = useState('');
  const [page, setPage] = useState(1);
  const [busy, setBusy] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [edited, setEdited] = useState<Fault | 'new' | null>(null);
  const [form, setForm] = useState<FaultForm>(blank);
  const [deleting, setDeleting] = useState<Fault | null>(null);
  const [assigning, setAssigning] = useState<Fault | null>(null);
  const [techId, setTechId] = useState('');
  const [technicians, setTechnicians] = useState<UserListItem[]>([]);
  const seq = useRef(0);
  const canManage = role === 'administrator' || role === 'manager';
  const base = `/api/parks/${parkId}/turbines/${turbineId}/faults`;

  const load = useCallback(async () => {
    const current = ++seq.current;
    setBusy(true); setError('');
    try {
      const [p, t, faults] = await Promise.all([
        request<Park>(`/api/parks/${parkId}`),
        request<Turbine>(`/api/parks/${parkId}/turbines/${turbineId}`),
        request<Paged<Fault>>(base + queryString({ page, pageSize: 8, search, priority, status }))
      ]);
      if (current === seq.current) { setPark(p); setTurbine(t); setResult(faults); }
    } catch (reason) { if (current === seq.current) setError(reason instanceof Error ? reason.message : 'Nepavyko gauti gedimų.'); }
    finally { if (current === seq.current) setBusy(false); }
  }, [base, page, parkId, priority, request, search, status, turbineId]);
  useEffect(() => { const timer = setTimeout(() => { void load(); }, 230); return () => clearTimeout(timer); }, [load]);
  function create() { setForm({ ...blank }); setEdited('new'); }
  async function edit(item: Fault) {
    if (role === 'technician') {
      try {
        const assignment = await request<{ technicianUserId: number | null }>(`${base}/${item.id}/assignment`);
        if (assignment.technicianUserId !== profile?.id) {
          toast('Šis gedimas jums nepriskirtas. Redaguoti negalima.', 'error'); return;
        }
      } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko patikrinti priskyrimo.', 'error'); return; }
    }
    setForm({ title: item.title, description: item.description, priority: item.priority, status: item.status });
    setEdited(item);
  }
  async function save(event: FormEvent) {
    event.preventDefault();
    if (!edited) return;
    setSaving(true);
    try {
      const path = edited === 'new' ? base : `${base}/${edited.id}`;
      await request<Fault>(path, { method: edited === 'new' ? 'POST' : 'PUT', body: form });
      toast(edited === 'new' ? 'Gedimas užregistruotas.' : 'Gedimo informacija atnaujinta.');
      setEdited(null); await load();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko išsaugoti gedimo.', 'error'); }
    finally { setSaving(false); }
  }
  async function remove() {
    if (!deleting) return;
    setSaving(true);
    try {
      await request<void>(`${base}/${deleting.id}`, { method: 'DELETE' });
      toast('Gedimo įrašas ištrintas.'); setDeleting(null);
      if (result?.items.length === 1 && page > 1) setPage(page - 1); else await load();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko pašalinti.', 'error'); }
    finally { setSaving(false); }
  }
  async function openAssignment(item: Fault) {
    setAssigning(item);
    setTechId('');
    try {
      const [list, current] = await Promise.all([
        request<UserListItem[]>(`/api/parks/${parkId}/technicians`),
        request<{ technicianUserId: number | null }>(`${base}/${item.id}/assignment`)
      ]);
      setTechnicians(list);
      setTechId(current.technicianUserId?.toString() || '');
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko gauti technikų.', 'error'); }
  }
  async function assign(event: FormEvent) {
    event.preventDefault();
    if (!assigning || !techId) return;
    setSaving(true);
    try {
      await request(`${base}/${assigning.id}/assignment`, { method: 'PUT', body: { technicianUserId: Number(techId) } });
      toast('Gedimas priskirtas technikui.');
      setAssigning(null);
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko paskirti techniko.', 'error'); }
    finally { setSaving(false); }
  }

  return <div className="page">
    <Link className="back-link" to={`/parks/${parkId}/turbines`}><ArrowLeft size={17} /> Grįžti į jėgaines</Link>
    <PageHeader kicker="TECHNINĖ PRIEŽIŪRA / GEDIMAI" title={turbine ? `Jėgainės ${turbine.name} gedimai` : 'Gedimų registras'}
      text={park ? `${park.name} · Registruoti gedimai, darbų būsenos ir prioritetai.` : 'Gedimų stebėsena ir techninė priežiūra.'}
      action={<button className="btn btn--primary" onClick={create}><Plus size={18} /> Registruoti gedimą</button>} />
    <section className="panel resource-panel">
      <div className="filters filters--three">
        <label className="search-field"><Search size={19} /><input type="search" placeholder="Ieškoti gedimo..." aria-label="Gedimų paieška" value={search} onChange={event => { setSearch(event.target.value); setPage(1); }} /></label>
        <select aria-label="Gedimo būsena" value={status} onChange={event => { setStatus(event.target.value); setPage(1); }}>
          <option value="">Visos būsenos</option><option value="new">Naujas</option><option value="in_progress">Vykdomas</option><option value="resolved">Išspręstas</option><option value="closed">Uždarytas</option>
        </select>
        <select aria-label="Gedimo prioritetas" value={priority} onChange={event => { setPriority(event.target.value); setPage(1); }}>
          <option value="">Visi prioritetai</option><option value="low">Žemas</option><option value="medium">Vidutinis</option><option value="high">Aukštas</option><option value="critical">Kritinis</option>
        </select>
      </div>
      {error && <ErrorPanel error={error} retry={() => void load()} />}
      {busy ? <Loading /> : !result?.items.length ? <Empty title="Gedimų nerasta" text="Šiai jėgainei nėra užregistruotų gedimų arba jie neatitinka filtrų." /> : <>
        <div className="resource-list">{result.items.map(item => <article key={item.id} className="resource-row resource-row--fault">
          <div className="resource-row__icon resource-row__icon--fault"><ClipboardList size={23} /></div>
          <div className="resource-row__body">
            <strong>{item.title}</strong><span className="line-clamp">{item.description}</span>
            <small>Gedimas #{item.id} · {new Date(item.reportedAt).toLocaleDateString('lt-LT')}</small>
          </div>
          <div className="chip-group"><StatusChip value={item.priority} /><StatusChip value={item.status} /></div>
          <div className="resource-row__actions">
            <button type="button" className="icon-btn outlined" onClick={() => void edit(item)} aria-label={`Redaguoti ${item.title}`} title="Redaguoti"><Pencil size={17} /></button>
            {canManage && <button className="icon-btn outlined" onClick={() => void openAssignment(item)} aria-label="Priskirti techniką" title="Priskirti techniką"><UserRoundPlus size={18} /></button>}
            {canManage && <button className="icon-btn outlined danger-hover" onClick={() => setDeleting(item)} aria-label={`Šalinti ${item.title}`} title="Šalinti"><Trash2 size={17} /></button>}
          </div>
        </article>)}</div>
        <Pagination page={result.page} totalPages={result.totalPages} total={result.total} onPage={setPage} />
      </>}
    </section>
    {edited && <Modal title={edited === 'new' ? 'Registruoti naują gedimą' : 'Redaguoti gedimą'} onClose={() => setEdited(null)}
      footer={<><button className="btn btn--ghost" disabled={saving} onClick={() => setEdited(null)}>Atšaukti</button><button type="submit" form="fault-form" className="btn btn--primary" disabled={saving}>{saving ? 'Saugoma...' : 'Išsaugoti'}</button></>}>
      <form className="stacked-form" id="fault-form" onSubmit={save}>
        <Field title="Gedimo pavadinimas"><input required minLength={3} maxLength={160} value={form.title} onChange={event => setForm({ ...form, title: event.target.value })} placeholder="Pvz., Generatorius kaista" /></Field>
        <Field title="Gedimo aprašymas"><textarea required rows={5} minLength={5} maxLength={2000} value={form.description} onChange={event => setForm({ ...form, description: event.target.value })} placeholder="Ką pastebėjote, kada ir kokiomis aplinkybėmis?" /></Field>
        <fieldset className="priority-field"><legend>Prioritetas</legend>
          <div className="radio-pills">{priorities.map(opt => <label key={opt.value} className={form.priority === opt.value ? 'radio-pill checked' : 'radio-pill'}>
            <input name="priority" type="radio" value={opt.value} checked={form.priority === opt.value} onChange={() => setForm({ ...form, priority: opt.value })} /><span>{opt.title}</span>
          </label>)}</div>
        </fieldset>
        <Field title="Gedimo būsena"><select value={form.status} onChange={event => setForm({ ...form, status: event.target.value as Fault['status'] })}>
          <option value="new">Naujas</option><option value="in_progress">Vykdomas</option><option value="resolved">Išspręstas</option><option value="closed">Uždarytas</option>
        </select></Field>
        {role === 'technician' && <p className="form-note">Redaguoti galima tik jums priskirtus gedimus. Naujai užregistruotas gedimas automatiškai priskiriamas jums.</p>}
      </form>
    </Modal>}
    {deleting && <ConfirmDialog subject={`gedimą „${deleting.title}“`} busy={saving} onCancel={() => setDeleting(null)} onConfirm={() => void remove()} />}
    {assigning && <Modal title="Paskirti atsakingą techniką" onClose={() => setAssigning(null)}
      footer={<><button className="btn btn--ghost" onClick={() => setAssigning(null)}>Atšaukti</button><button className="btn btn--primary" type="submit" form="assignment-form" disabled={!techId || saving}>{saving ? 'Saugoma...' : 'Paskirti'}</button></>}>
      <p className="muted small">Gedimas: <strong>{assigning.title}</strong></p>
      <form id="assignment-form" className="stacked-form" onSubmit={assign}>
        <Field title="Technikas"><select value={techId} required onChange={event => setTechId(event.target.value)}>
          <option value="">Pasirinkite techniką</option>
          {technicians.map(user => <option key={user.id} value={user.id}>{user.displayName} · {user.email}</option>)}
        </select></Field>
        {technicians.length === 0 && <p className="form-note">Šiam parkui dar nepriskirta technikų. Administratorius juos gali priskirti naudotojų valdymo puslapyje.</p>}
      </form>
    </Modal>}
  </div>;
}
