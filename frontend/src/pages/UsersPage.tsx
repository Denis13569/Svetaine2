import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Pencil, Plus, Search, ShieldCheck, Trash2, UserRound } from 'lucide-react';
import { useAuth } from '../auth/AuthProvider';
import { useToast } from '../components/ToastProvider';
import { ConfirmDialog, Empty, ErrorPanel, Field, Loading, Modal, PageHeader } from '../components/UI';
import type { Member, Paged, Park, Role, UserListItem } from '../types';
import { roleNames } from '../types';

export function UsersPage() {
  const { request } = useAuth();
  const toast = useToast();
  const [users, setUsers] = useState<UserListItem[]>([]);
  const [parks, setParks] = useState<Park[]>([]);
  const [parkId, setParkId] = useState('');
  const [members, setMembers] = useState<Member[]>([]);
  const [filter, setFilter] = useState('');
  const [busy, setBusy] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [editing, setEditing] = useState<UserListItem | null>(null);
  const [newRole, setNewRole] = useState<Role>('technician');
  const [adding, setAdding] = useState(false);
  const [newUserId, setNewUserId] = useState('');
  const [removing, setRemoving] = useState<Member | null>(null);

  const load = useCallback(async () => {
    setBusy(true); setError('');
    try {
      const [userData, first] = await Promise.all([
        request<UserListItem[]>('/api/users'), request<Paged<Park>>('/api/parks?page=1&pageSize=100')
      ]);
      const list = [...first.items];
      for (let page = 2; page <= first.totalPages; page++) {
        const next = await request<Paged<Park>>(`/api/parks?page=${page}&pageSize=100`);
        list.push(...next.items);
      }
      setUsers(userData);
      setParks(list);
      setParkId(current => current || (list[0] ? String(list[0].id) : ''));
    } catch (reason) { setError(reason instanceof Error ? reason.message : 'Nepavyko įkelti naudotojų.'); }
    finally { setBusy(false); }
  }, [request]);
  const loadMembers = useCallback(async () => {
    if (!parkId) { setMembers([]); return; }
    try { setMembers(await request<Member[]>(`/api/parks/${parkId}/members`)); }
    catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko gauti narių.', 'error'); }
  }, [parkId, request, toast]);
  useEffect(() => { void load(); }, [load]);
  useEffect(() => { void loadMembers(); }, [loadMembers]);

  async function updateRole(event: FormEvent) {
    event.preventDefault();
    if (!editing) return;
    setSaving(true);
    try {
      await request(`/api/users/${editing.id}/role`, { method: 'PUT', body: { role: newRole } });
      toast('Naudotojo rolė pakeista. Ankstesnė sesija atšaukta.');
      setEditing(null); await load(); await loadMembers();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko pakeisti rolės.', 'error'); }
    finally { setSaving(false); }
  }
  async function addMember(event: FormEvent) {
    event.preventDefault();
    if (!parkId || !newUserId) return;
    setSaving(true);
    try {
      await request(`/api/parks/${parkId}/members`, { method: 'POST', body: { userId: Number(newUserId) } });
      toast('Naudotojas priskirtas parkui.');
      setAdding(false); setNewUserId(''); await loadMembers();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko priskirti.', 'error'); }
    finally { setSaving(false); }
  }
  async function removeMember() {
    if (!parkId || !removing) return;
    setSaving(true);
    try {
      await request<void>(`/api/parks/${parkId}/members/${removing.userId}`, { method: 'DELETE' });
      toast('Prieiga prie parko panaikinta.');
      setRemoving(null); await loadMembers();
    } catch (reason) { toast(reason instanceof Error ? reason.message : 'Nepavyko pašalinti.', 'error'); }
    finally { setSaving(false); }
  }
  const visible = users.filter(user => [user.email, user.displayName, roleNames[user.role]].join(' ').toLowerCase().includes(filter.toLowerCase()));
  return <div className="page">
    <PageHeader kicker="ADMINISTRAVIMAS / NAUDOTOJAI" title="Naudotojų valdymas"
      text="Valdykite darbuotojų roles ir suteikite prieigą prie konkrečių parkų." />
    {error && <ErrorPanel error={error} retry={() => void load()} />}
    {busy ? <Loading /> : <div className="user-sections">
      <section className="panel resource-panel">
        <div className="panel__heading"><div><p className="eyebrow">DARBUOTOJAI</p><h2>Registruoti naudotojai</h2></div><ShieldCheck size={20} /></div>
        <div className="filters"><label className="search-field"><Search size={19} />
          <input type="search" value={filter} onChange={event => setFilter(event.target.value)} placeholder="Ieškoti pagal vardą ar el. paštą" aria-label="Ieškoti naudotojų" />
        </label></div>
        {visible.length === 0 ? <Empty title="Naudotojų nerasta" text="Pakeiskite paieškos žodį." /> : <div className="resource-list">
          {visible.map(user => <div key={user.id} className="resource-row">
            <div className="resource-row__icon"><UserRound size={22} /></div>
            <div className="resource-row__body"><strong>{user.displayName}</strong><span>{user.email}</span><small>ID: {user.id} · {user.isActive ? 'Aktyvi paskyra' : 'Neaktyvi'}</small></div>
            <span className="user-role">{roleNames[user.role]}</span>
            <button className="icon-btn outlined" title="Keisti rolę" aria-label={`Keisti naudotojo ${user.displayName} rolę`} onClick={() => { setEditing(user); setNewRole(user.role); }}><Pencil size={17} /></button>
          </div>)}
        </div>}
      </section>
      <section className="panel resource-panel">
        <div className="panel__heading"><div><p className="eyebrow">PARKŲ PRIEIGA</p><h2>Darbuotojų priskyrimai</h2></div><button className="btn btn--outline btn--small" disabled={!parkId} onClick={() => setAdding(true)}><Plus size={16} /> Priskirti</button></div>
        <Field title="Pasirinkite parką"><select value={parkId} onChange={event => setParkId(event.target.value)}>{parks.map(park => <option key={park.id} value={park.id}>{park.name}</option>)}</select></Field>
        <div className="member-list">{members.length ? members.map(member => <div key={member.userId} className="member-item">
          <span className="avatar avatar--small">{member.displayName.slice(0, 1)}</span>
          <span><strong>{member.displayName}</strong><small>{roleNames[member.role]} · {member.email}</small></span>
          <button className="icon-btn outlined danger-hover" title="Panaikinti prieigą" aria-label={`Pašalinti ${member.displayName} iš parko`} onClick={() => setRemoving(member)}><Trash2 size={17} /></button>
        </div>) : <div className="empty-simple">Šiam parkui darbuotojų dar nepriskirta.</div>}</div>
      </section>
    </div>}
    {editing && <Modal title="Keisti naudotojo rolę" onClose={() => setEditing(null)} footer={<>
      <button className="btn btn--ghost" onClick={() => setEditing(null)} disabled={saving}>Atšaukti</button>
      <button className="btn btn--primary" type="submit" form="role-form" disabled={saving}>{saving ? 'Saugoma...' : 'Pakeisti rolę'}</button>
    </>}><p className="muted small">{editing.displayName} · {editing.email}</p>
      <form id="role-form" className="stacked-form" onSubmit={updateRole}><Field title="Nauja rolė">
        <select value={newRole} onChange={event => setNewRole(event.target.value as Role)}>
          <option value="technician">Technikas</option><option value="manager">Parko valdytojas</option><option value="administrator">Administratorius</option>
        </select></Field><p className="form-note">Pakeitus rolę, senieji naudotojo JWT ir atnaujinimo žetonai nebegalios.</p>
      </form>
    </Modal>}
    {adding && <Modal title="Priskirti naudotoją parkui" onClose={() => setAdding(false)}
      footer={<><button className="btn btn--ghost" onClick={() => setAdding(false)}>Atšaukti</button><button className="btn btn--primary" type="submit" form="member-form" disabled={saving || !newUserId}>Priskirti</button></>}>
      <form className="stacked-form" id="member-form" onSubmit={addMember}>
        <Field title="Darbuotojas"><select required value={newUserId} onChange={event => setNewUserId(event.target.value)}>
          <option value="">Pasirinkite darbuotoją</option>
          {users.filter(user => user.isActive && !members.some(member => member.userId === user.id)).map(user =>
            <option key={user.id} value={user.id}>{user.displayName} · {roleNames[user.role]}</option>)}
        </select></Field>
      </form>
    </Modal>}
    {removing && <ConfirmDialog subject={`${removing.displayName} prieigą prie parko`} onCancel={() => setRemoving(null)} onConfirm={() => void removeMember()} busy={saving} />}
  </div>;
}
