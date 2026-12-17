import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { ArrowRight, MapPinned, Pencil, Plus, Search, Trash2, Wind } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/AuthProvider';
import { useToast } from '../components/ToastProvider';
import { ConfirmDialog, Empty, ErrorPanel, Field, Loading, Modal, PageHeader, Pagination, StatusChip } from '../components/UI';
import { queryString } from '../api';
import type { Paged, Park } from '../types';

type ParkForm = Pick<Park, 'name' | 'location' | 'description' | 'status'>;
const blank: ParkForm = { name: '', location: '', description: '', status: 'active' };

export function ParksPage() {
  const { request, role } = useAuth();
  const toast = useToast();
  const [results, setResults] = useState<Paged<Park> | null>(null);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [busy, setBusy] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [edited, setEdited] = useState<Park | 'new' | null>(null);
  const [form, setForm] = useState<ParkForm>(blank);
  const [deleting, setDeleting] = useState<Park | null>(null);
  const sequence = useRef(0);

  const load = useCallback(async () => {
    const current = ++sequence.current;
    setBusy(true); setError('');
    try {
      const data = await request<Paged<Park>>('/api/parks' + queryString({ page, pageSize: 8, search, status }));
      if (current === sequence.current) setResults(data);
    } catch (reason) { if (current === sequence.current) setError(reason instanceof Error ? reason.message : 'Nepavyko gauti parkų.'); }
    finally { if (current === sequence.current) setBusy(false); }
  }, [page, request, search, status]);

  useEffect(() => { const timer = setTimeout(() => { void load(); }, 230); return () => clearTimeout(timer); }, [load]);
  function openCreate() { setForm({ ...blank }); setEdited('new'); }
  function openEdit(park: Park) { setForm({ name: park.name, location: park.location, description: park.description, status: park.status }); setEdited(park); }
  async function save(event: FormEvent) {
    event.preventDefault();
    if (!edited) return;
    setSaving(true);
    try {
      if (edited === 'new') {
        await request<Park>('/api/parks', { method: 'POST', body: form });
        toast('Vėjo parkas sukurtas.');
      } else {
        await request<Park>(`/api/parks/${edited.id}`, { method: 'PUT', body: form });
        toast('Parko informacija atnaujinta.');
      }
      setEdited(null); await load();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko išsaugoti.', 'error'); }
    finally { setSaving(false); }
  }
  async function remove() {
    if (!deleting) return;
    setSaving(true);
    try {
      await request<void>(`/api/parks/${deleting.id}`, { method: 'DELETE' });
      toast('Parkas pašalintas.');
      setDeleting(null);
      if (results?.items.length === 1 && page > 1) setPage(page - 1);
      else await load();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko pašalinti.', 'error'); }
    finally { setSaving(false); }
  }
  return <div className="page">
    <PageHeader kicker="TURTO VALDYMAS / PARKAI" title="Vėjo parkai"
      text="Visi jums pasiekiami vėjo parkai vienoje vietoje."
      action={role === 'administrator' ? <button className="btn btn--primary" onClick={openCreate}><Plus size={18} /> Naujas parkas</button> : undefined} />
    <div className="panel resource-panel">
      <div className="filters">
        <label className="search-field"><Search size={19} /><input type="search" value={search}
          placeholder="Ieškoti pagal pavadinimą, vietovę..." onChange={event => { setSearch(event.target.value); setPage(1); }} aria-label="Parkų paieška" /></label>
        <select value={status} aria-label="Filtruoti pagal būseną" onChange={event => { setStatus(event.target.value); setPage(1); }}>
          <option value="">Visos būsenos</option><option value="active">Aktyvus</option><option value="planned">Planuojamas</option><option value="inactive">Neaktyvus</option>
        </select>
      </div>
      {error && <ErrorPanel error={error} retry={() => void load()} />}
      {busy ? <Loading /> : !results?.items.length ? <Empty title="Parkų nerasta" text={role === 'technician' ? 'Administratorius dar nepriskyrė jums parkų arba paieškos filtrai per griežti.' : 'Pabandykite pakeisti filtrus arba sukurkite naują parką.'} /> : <>
        <div className="resource-list">
          {results.items.map(park => <article key={park.id} className="resource-row">
            <div className="resource-row__icon"><MapPinned size={23} /></div>
            <div className="resource-row__body">
              <strong>{park.name}</strong><span>{park.location}</span>
              <small>Parko ID: {park.id} · Sukurta {new Date(park.createdAt).toLocaleDateString('lt-LT')}</small>
            </div>
            <StatusChip value={park.status} />
            <div className="resource-row__actions">
              <Link className="btn btn--outline btn--small" to={`/parks/${park.id}/turbines`}><Wind size={16} /> Jėgainės <ArrowRight size={15} /></Link>
              {(role === 'administrator' || role === 'manager') && <button className="icon-btn outlined" title="Redaguoti parką" aria-label={`Redaguoti ${park.name}`} onClick={() => openEdit(park)}><Pencil size={17} /></button>}
              {role === 'administrator' && <button className="icon-btn outlined danger-hover" title="Šalinti parką" aria-label={`Šalinti ${park.name}`} onClick={() => setDeleting(park)}><Trash2 size={17} /></button>}
            </div>
          </article>)}
        </div>
        <Pagination page={results.page} totalPages={results.totalPages} total={results.total} onPage={setPage} />
      </>}
    </div>
    {edited && <Modal title={edited === 'new' ? 'Naujas vėjo parkas' : 'Redaguoti parką'} onClose={() => setEdited(null)}
      footer={<><button className="btn btn--ghost" disabled={saving} onClick={() => setEdited(null)}>Atšaukti</button><button className="btn btn--primary" type="submit" form="park-form" disabled={saving}>{saving ? 'Saugoma...' : 'Išsaugoti'}</button></>}>
      <form id="park-form" className="stacked-form" onSubmit={save}>
        <Field title="Parko pavadinimas"><input required minLength={2} maxLength={120} value={form.name} onChange={event => setForm({ ...form, name: event.target.value })} placeholder="Pvz., Šilutės vėjo parkas" /></Field>
        <Field title="Vietovė"><input required minLength={2} maxLength={160} value={form.location} onChange={event => setForm({ ...form, location: event.target.value })} placeholder="Rajonas arba savivaldybė" /></Field>
        <Field title="Parko būsena"><select value={form.status} onChange={event => setForm({ ...form, status: event.target.value as Park['status'] })}><option value="active">Aktyvus</option><option value="planned">Planuojamas</option><option value="inactive">Neaktyvus</option></select></Field>
        <Field title="Aprašymas"><textarea value={form.description} rows={4} maxLength={1000} onChange={event => setForm({ ...form, description: event.target.value })} placeholder="Papildoma informacija apie parką..." /></Field>
      </form>
    </Modal>}
    {deleting && <ConfirmDialog subject={`parką „${deleting.name}“`} busy={saving} onCancel={() => setDeleting(null)} onConfirm={() => void remove()} />}
  </div>;
}
