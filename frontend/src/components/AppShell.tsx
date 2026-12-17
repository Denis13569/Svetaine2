import { useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { ArrowUpRight, LayoutDashboard, LogOut, MapPinned, Menu, ShieldCheck, Users, Wind, X } from 'lucide-react';
import { useAuth } from '../auth/AuthProvider';
import { roleNames } from '../types';
import { useToast } from './ToastProvider';

export function AppShell() {
  const { profile, role, signOut } = useAuth();
  const toast = useToast();
  const [menu, setMenu] = useState(false);
  const location = useLocation();
  const navigate = useNavigate();
  const links = [
    { href: '/', label: 'Apžvalga', icon: LayoutDashboard },
    { href: '/parks', label: 'Vėjo parkai', icon: MapPinned },
    ...(role === 'administrator' ? [{ href: '/users', label: 'Naudotojai', icon: Users }] : [])
  ];
  async function logout() {
    await signOut();
    navigate('/', { replace: true });
    toast('Sėkmingai atsijungta.');
  }
  return <div className="app-shell">
    <aside className={`sidebar ${menu ? 'sidebar--open' : ''}`}>
      <NavLink className="brand" to="/" onClick={() => setMenu(false)}>
        <span className="brand__symbol"><Wind size={25} strokeWidth={2.2} /></span>
        <span><strong>WindGuard</strong><small>Energy operations</small></span>
      </NavLink>
      <div className="sidebar__label">DARBO ERDVĖ</div>
      <nav className="sidebar__nav" aria-label="Pagrindinė navigacija">
        {links.map(({ href, label, icon: Icon }) => <NavLink key={href} to={href}
          end={href === '/'} onClick={() => setMenu(false)}
          className={({ isActive }) => `nav-link ${isActive || (href === '/parks' && location.pathname.startsWith('/parks/')) ? 'nav-link--active' : ''}`}>
          <Icon size={20} /> <span>{label}</span>
        </NavLink>)}
      </nav>
      <div className="sidebar__bottom">
        <div className="sidebar-tip">
          <div className="sidebar-tip__icon"><ShieldCheck size={19} /></div>
          <strong>Viskas vienoje vietoje</strong>
          <p>Stebėkite jėgaines ir gedimų šalinimo eigą.</p>
          <span>Saugi darbo aplinka <ArrowUpRight size={14} /></span>
        </div>
        <div className="sidebar-user">
          <div className="avatar">{(profile?.displayName || 'WG').slice(0, 1).toUpperCase()}</div>
          <div><strong>{profile?.displayName || 'Naudotojas'}</strong><small>{role ? roleNames[role] : 'Prisijungta'}</small></div>
          <button type="button" className="icon-btn" onClick={logout} title="Atsijungti" aria-label="Atsijungti"><LogOut size={18} /></button>
        </div>
      </div>
    </aside>
    {menu && <button type="button" className="mobile-backdrop" onClick={() => setMenu(false)} aria-label="Uždaryti meniu" />}
    <div className="app-main">
      <header className="topbar">
        <div className="topbar__left">
          <button type="button" className="icon-btn mobile-menu" aria-label={menu ? 'Uždaryti meniu' : 'Atidaryti meniu'}
            aria-expanded={menu} onClick={() => setMenu(!menu)}>{menu ? <X size={23} /> : <Menu size={23} />}</button>
          <span className="topbar__breadcrumb">WindGuard <span>/</span> <b>{location.pathname.startsWith('/users') ? 'Naudotojai' : location.pathname.startsWith('/parks') ? 'Vėjo parkai' : 'Apžvalga'}</b></span>
        </div>
        <div className="topbar__right"><span className="online-dot" /><span>Sistema veikia lokaliai</span></div>
      </header>
      <main className="main-content"><Outlet /></main>
      <footer className="footer">
        <span>© {new Date().getFullYear()} WindGuard · Vėjo parkų valdymas</span>
        <span>REST API <span className="footer-dot">·</span> React + TypeScript</span>
      </footer>
    </div>
  </div>;
}
