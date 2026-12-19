import { useEffect, useState, type ReactNode } from 'react';
import { NavLink, useLocation, useNavigate } from 'react-router-dom';
import { Archive, BarChart3, Barcode, Bell, Boxes, Building2, ChevronDown, CircleDollarSign, ClipboardList, FileText, LayoutDashboard, LogOut, Menu, Package, PanelLeftClose, PanelLeftOpen, Plus, Search, Settings, ShieldCheck, ShoppingCart, Store, Truck, UserRound, Users, Warehouse, X } from 'lucide-react';
import { useAuth } from '../auth/AuthContext';

const groups = [
  { label: 'PËRMBLEDHJE', items: [{ to: '/dashboard', icon: LayoutDashboard, label: 'Paneli kryesor' }] },
  { label: 'INVENTARI', items: [{ to: '/products', icon: Package, label: 'Produktet' }, { to: '/categories', icon: Boxes, label: 'Kategoritë' }, { to: '/warehouses', icon: Warehouse, label: 'Magazinat' }, { to: '/stock/movements', icon: Archive, label: 'Lëvizjet e stokut' }, { to: '/stock/transfer', icon: Truck, label: 'Transferi i stokut' }] },
  { label: 'BLERJE & SHITJE', items: [{ to: '/sales/pos', icon: Barcode, label: 'Shitje me skaner' }, { to: '/suppliers', icon: Building2, label: 'Furnitorët' }, { to: '/purchases', icon: ShoppingCart, label: 'Blerjet' }, { to: '/customers', icon: Users, label: 'Klientët' }, { to: '/sales-orders', icon: ClipboardList, label: 'Porositë e shitjes' }, { to: '/invoices', icon: FileText, label: 'Faturat' }] },
  { label: 'FINANCA', items: [{ to: '/payments', icon: CircleDollarSign, label: 'Pagesat' }, { to: '/expenses', icon: Store, label: 'Shpenzimet' }, { to: '/reports', icon: BarChart3, label: 'Raportet' }] },
  { label: 'ADMINISTRIM', items: [{ to: '/users', icon: UserRound, label: 'Përdoruesit' }, { to: '/roles', icon: ShieldCheck, label: 'Rolet & lejet' }, { to: '/audit-logs', icon: ClipboardList, label: 'Regjistri i auditit' }, { to: '/settings', icon: Settings, label: 'Konfigurimet' }] },
];

export function AppLayout({ children }: { children: ReactNode }) {
  const { user, logout, demoMode } = useAuth();
  const [collapsed, setCollapsed] = useState(false); const [mobile, setMobile] = useState(false); const [profile, setProfile] = useState(false); const [notices, setNotices] = useState(false); const [search, setSearch] = useState(false);
  const location = useLocation(); const navigate = useNavigate();
  useEffect(() => setMobile(false), [location.pathname]);
  useEffect(() => { const onKey = (e: KeyboardEvent) => { if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); setSearch(true); } }; window.addEventListener('keydown', onKey); return () => window.removeEventListener('keydown', onKey); }, []);
  const initials = `${user?.firstName[0] ?? ''}${user?.lastName[0] ?? ''}`;
  return <div className={`app-shell ${collapsed ? 'sidebar-collapsed' : ''}`}>
    {mobile && <div className="mobile-overlay" onClick={() => setMobile(false)} />}
    <aside className={`sidebar ${mobile ? 'mobile-open' : ''}`}>
      <div className="brand"><div className="brand-symbol"><span>B</span><span>G</span></div><div className="brand-copy"><strong>BLINI GROUP</strong><small>DEMO</small></div><button className="mobile-close" onClick={() => setMobile(false)}><X /></button></div>
      <nav>{groups.map(group => <div className="nav-group" key={group.label}><div className="nav-label">{group.label}</div>{group.items.map(item => <NavLink key={item.to} to={item.to} className={({ isActive }) => isActive ? 'nav-item active' : 'nav-item'} title={item.label}><item.icon size={19} strokeWidth={1.8} /><span>{item.label}</span></NavLink>)}</div>)}</nav>
      <div className="sidebar-foot"><div className="support-card"><div className="support-icon">BG</div><div><strong>Blini Support</strong><span>demo@example.com</span></div></div><button className="collapse-btn" onClick={() => setCollapsed(!collapsed)}>{collapsed ? <PanelLeftOpen size={18} /> : <PanelLeftClose size={18} />}<span>Palos menunë</span></button></div>
    </aside>
    <section className="main-area">
      <header className="topbar"><button className="menu-btn" onClick={() => setMobile(true)}><Menu size={22} /></button><button className="global-search" onClick={() => setSearch(true)}><Search size={18} /><span>Kërko produkte, klientë, fatura…</span><kbd>⌘ K</kbd></button><div className="top-actions">
        {demoMode && <span className="demo-pill">DEMO</span>}
        <button className="top-icon" onClick={() => setNotices(!notices)}><Bell size={20} /><i>2</i></button>
        <div className="profile-wrap"><button className="profile-btn" onClick={() => setProfile(!profile)}><span className="avatar">{initials}</span><span className="profile-copy"><strong>{user?.firstName} {user?.lastName}</strong><small>{user?.role}</small></span><ChevronDown size={16} /></button>
          {profile && <div className="dropdown profile-menu"><button onClick={() => navigate('/company')}><UserRound size={17} />Profili im</button><button onClick={() => navigate('/settings')}><Settings size={17} />Konfigurimet</button><hr /><button className="danger-text" onClick={async () => { await logout(); navigate('/login'); }}><LogOut size={17} />Dil nga sistemi</button></div>}
        </div>
      </div></header>
      {notices && <div className="dropdown notice-menu"><div className="notice-head"><strong>Njoftimet</strong><button onClick={() => navigate('/notifications')}>Shiko të gjitha</button></div><div className="notice-item"><span className="notice-dot red" /><div><strong>Stok i ulët</strong><p>Kontrolloni gjendjen e stokut.</p><small>12 min më parë</small></div></div><div className="notice-item"><span className="notice-dot amber" /><div><strong>Faturë e papaguar</strong><p>Shikoni detyrimet në listën e faturave.</p><small>1 orë më parë</small></div></div></div>}
      <main className="content">{children}</main>
      <footer className="footer"><span>© 2026 Blini Group Demo</span><span>ERP v1.0 · Demonstrim lokal</span></footer>
    </section>
    {search && <div className="command-backdrop" onClick={() => setSearch(false)}><div className="command" onClick={e => e.stopPropagation()}><div className="command-input"><Search size={20} /><input autoFocus placeholder="Kërko kudo në sistem…" /><button onClick={() => setSearch(false)}>ESC</button></div><div className="command-section"><small>VEPRIME TË SHPEJTA</small><button onClick={() => { navigate('/products/new'); setSearch(false); }}><Plus size={18} /><span>Shto produkt të ri</span><kbd>Produkt</kbd></button><button onClick={() => { navigate('/invoices'); setSearch(false); }}><FileText size={18} /><span>Krijo faturë të re</span><kbd>Shitje</kbd></button><button onClick={() => { navigate('/customers'); setSearch(false); }}><Users size={18} /><span>Kërko klient</span><kbd>Klientë</kbd></button></div></div></div>}
  </div>;
}
