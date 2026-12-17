import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { ArrowLeft, ArrowRight, Pencil, Plus, Search, Trash2, Wind } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { useAuth } from '../auth/AuthProvider';
import { useToast } from '../components/ToastProvider';
import { queryString } from '../api';
import { ConfirmDialog, Empty, ErrorPanel, Field, Loading, Modal, PageHeader, Pagination, StatusChip } from '../components/UI';
import type { Paged, Park, Turbine } from '../types';

type TurbineForm = Pick<Turbine, 'name' | 'manufacturer' | 'model' | 'ratedPowerKw' | 'status'>;
const blank: TurbineForm = { name: '', manufacturer: '', model: '', ratedPowerKw: 3400, status: 'operating' };

export function TurbinesPage() {
  const { parkId: param } = useParams();
  const parkId = Number(param);
  const { request, role } = useAuth();
  const toast = useToast();
  const [park, setPark] = useState<Park | null>(null);
  const [results, setResults] = useState<Paged<Turbine> | null>(null);
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [page, setPage] = useState(1);
  const [busy, setBusy] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [edited, setEdited] = useState<Turbine | 'new' | null>(null);
  const [form, setForm] = useState<TurbineForm>(blank);
  const [deleting, setDeleting] = useState<Turbine | null>(null);
  const sequence = useRef(0);
  const canManage = role === 'administrator' || role === 'manager';

  const load = useCallback(async () => {
    const id = ++sequence.current;
    setBusy(true); setError('');
    try {
      const [parkData, turbines] = await Promise.all([
        request<Park>(`/api/parks/${parkId}`),
        request<Paged<Turbine>>(`/api/parks/${parkId}/turbines` + queryString({ page, pageSize: 8, search, status }))
      ]);
      if (sequence.current === id) { setPark(parkData); setResults(turbines); }
    } catch (reason) { if (sequence.current === id) setError(reason instanceof Error ? reason.message : 'Nepavyko įkelti jėgainių.'); }
    finally { if (sequence.current === id) setBusy(false); }
  }, [parkId, page, request, search, status]);
  useEffect(() => { const timer = setTimeout(() => { void load(); }, 230); return () => clearTimeout(timer); }, [load]);
  function openCreate() { setForm({ ...blank }); setEdited('new'); }
  function openEdit(turbine: Turbine) { setForm({ name: turbine.name, manufacturer: turbine.manufacturer, model: turbine.model, ratedPowerKw: turbine.ratedPowerKw, status: turbine.status }); setEdited(turbine); }
  async function save(event: FormEvent) {
    event.preventDefault();
    if (!edited) return;
    setSaving(true);
    try {
      const url = edited === 'new' ? `/api/parks/${parkId}/turbines` : `/api/parks/${parkId}/turbines/${edited.id}`;
      await request<Turbine>(url, { method: edited === 'new' ? 'POST' : 'PUT', body: form });
      toast(edited === 'new' ? 'Jėgainė sukurta.' : 'Jėgainė atnaujinta.');
      setEdited(null); await load();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko išsaugoti jėgainės.', 'error'); }
    finally { setSaving(false); }
  }
  async function remove() {
    if (!deleting) return;
    setSaving(true);
    try {
      await request<void>(`/api/parks/${parkId}/turbines/${deleting.id}`, { method: 'DELETE' });
      toast('Jėgainė pašalinta.'); setDeleting(null);
      if (results?.items.length === 1 && page > 1) setPage(page - 1); else await load();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko pašalinti jėgainės.', 'error'); }
    finally { setSaving(false); }
  }
  return <div className="page">
    <Link className="back-link" to="/parks"><ArrowLeft size={17} /> Grįžti į parkus</Link>
    <PageHeader kicker="TURTO VALDYMAS / JĖGAINĖS" title={park?.name || 'Parko jėgainės'}
      text="Peržiūrėkite parko jėgainių techninę informaciją ir registruotus gedimus."
      action={canManage ? <button className="btn btn--primary" onClick={openCreate}><Plus size={18} /> Nauja jėgainė</button> : undefined} />
    <section className="panel resource-panel">
      <div className="filters">
        <label className="search-field"><Search size={19} /><input aria-label="Jėgainių paieška" type="search" placeholder="Ieškoti pagal pavadinimą, modelį..." value={search} onChange={event => { setSearch(event.target.value); setPage(1); }} /></label>
        <select aria-label="Filtruoti jėgaines pagal būseną" value={status} onChange={event => { setStatus(event.target.value); setPage(1); }}>
          <option value="">Visos būsenos</option><option value="operating">Veikiančios</option><option value="stopped">Sustabdytos</option><option value="maintenance">Prižiūrimos</option>
        </select>
      </div>
      {error && <ErrorPanel error={error} retry={() => void load()} />}
      {busy ? <Loading /> : !results?.items.length ? <Empty title="Jėgainių nerasta" text="Pakeiskite paieškos filtrus arba pridėkite naują jėgainę." /> : <>
        <div className="resource-list">{results.items.map(turbine => <article className="resource-row" key={turbine.id}>
          <div className="resource-row__icon"><Wind size={24} /></div>
          <div className="resource-row__body"><strong>{turbine.name}</strong><span>{turbine.manufacturer} · {turbine.model}</span>
            <small>Nominalioji galia: {turbine.ratedPowerKw.toLocaleString('lt-LT')} kW</small>
          </div>
          <StatusChip value={turbine.status} />
          <div className="resource-row__actions">
            <Link className="btn btn--outline btn--small" to={`/parks/${parkId}/turbines/${turbine.id}/faults`}>Gedimai <ArrowRight size={16} /></Link>
            {canManage && <button className="icon-btn outlined" aria-label={`Redaguoti ${turbine.name}`} onClick={() => openEdit(turbine)}><Pencil size={17} /></button>}
            {role === 'administrator' && <button className="icon-btn outlined danger-hover" aria-label={`Šalinti ${turbine.name}`} onClick={() => setDeleting(turbine)}><Trash2 size={17} /></button>}
          </div>
        </article>)}</div>
        <Pagination page={results.page} totalPages={results.totalPages} total={results.total} onPage={setPage} />
      </>}
    </section>
    {edited && <Modal title={edited === 'new' ? 'Registruoti jėgainę' : 'Redaguoti jėgainę'} onClose={() => setEdited(null)}
      footer={<><button className="btn btn--ghost" onClick={() => setEdited(null)} disabled={saving}>Atšaukti</button><button className="btn btn--primary" type="submit" form="turbine-form" disabled={saving}>{saving ? 'Saugoma...' : 'Išsaugoti'}</button></>}>
      <form className="stacked-form" id="turbine-form" onSubmit={save}>
        <Field title="Jėgainės pavadinimas"><input required minLength={2} maxLength={120} value={form.name} onChange={event => setForm({ ...form, name: event.target.value })} placeholder="Pvz., WT-01" /></Field>
        <div className="form-grid">
          <Field title="Gamintojas"><input required minLength={2} maxLength={120} value={form.manufacturer} onChange={event => setForm({ ...form, manufacturer: event.target.value })} placeholder="Vestas" /></Field>
          <Field title="Modelis"><input required minLength={2} maxLength={120} value={form.model} onChange={event => setForm({ ...form, model: event.target.value })} placeholder="V126" /></Field>
        </div>
        <div className="form-grid">
          <Field title="Nominalioji galia (kW)"><input type="number" min={0.01} max={100000} step={0.01} required value={form.ratedPowerKw} onChange={event => setForm({ ...form, ratedPowerKw: Number(event.target.value) })} /></Field>
          <Field title="Eksploatacinė būsena"><select value={form.status} onChange={event => setForm({ ...form, status: event.target.value as Turbine['status'] })}><option value="operating">Veikianti</option><option value="stopped">Sustabdyta</option><option value="maintenance">Prižiūrima</option></select></Field>
        </div>
      </form>
    </Modal>}
    {deleting && <ConfirmDialog subject={`jėgainę „${deleting.name}“`} busy={saving} onCancel={() => setDeleting(null)} onConfirm={() => void remove()} />}
  </div>;
}
