import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, Barcode, Box, Building2, Edit3, History, MapPin, PackageCheck, ShoppingBag } from 'lucide-react';
import { useQuery } from '@tanstack/react-query';
import { api, money, number } from '../lib/api';
import { demoProducts } from '../lib/demo';
import { PageHeader, StatusBadge } from '../components/ui';
import { useAuth } from '../auth/AuthContext';

export default function ProductDetailsPage() {
  const { demoMode } = useAuth();
  const { id = '' } = useParams();
  const demo = demoMode ? (demoProducts.find(x => x.id === id) ?? demoProducts[0]) : undefined;
  const { data: p } = useQuery({ queryKey: ['product', id, demoMode], queryFn: async () => (await api.get(`/products/${id}`)).data, enabled: !demoMode, initialData: demo });

  if (!p) return <div className="app-loader"><span className="loader-mark">BG</span><span>Po ngarkohet produkti…</span></div>;

  const stock = p.currentStock ?? p.stocks?.reduce((a: number, s: { quantity: number }) => a + Number(s.quantity), 0) ?? 0;
  const reserved = p.reservedStock ?? p.stocks?.reduce((a: number, s: { reserved: number }) => a + Number(s.reserved), 0) ?? 0;
  const customsDutyAmount = Number(p.customsDutyAmount ?? 0);
  const importVatAmount = Number(p.importVatAmount ?? 0);
  const landedCost = Number(p.purchasePrice) + customsDutyAmount + importVatAmount;
  const margin = Number(p.sellingPrice) ? ((Number(p.sellingPrice) - landedCost) / Number(p.sellingPrice) * 100).toFixed(1) : '0.0';

  return <>
    <PageHeader eyebrow="DETAJET E PRODUKTIT" title={p.name} description={`${p.sku} · ${p.barcode}`} actions={<><Link className="btn btn-ghost" to="/products"><ArrowLeft size={17} /> Produktet</Link><Link className="btn btn-primary" to={`/products/${id}/edit`}><Edit3 size={17} /> Ndrysho</Link></>} />
    <div className="product-detail-grid">
      <section className="panel product-hero">
        <div className="product-big-image"><span>{p.category?.name ?? p.category}</span><Box size={84} /></div>
        <div className="product-summary"><div><StatusBadge value={p.status} /><span className="category-pill">{p.category?.name ?? p.category}</span></div><h2>{p.name}</h2><p>{p.description || 'Produkt premium nga katalogu Blini Group, i përzgjedhur për cilësi dhe jetëgjatësi.'}</p><div className="product-codes"><div><Barcode /><span><small>SKU</small><strong>{p.sku}</strong></span></div><div><Barcode /><span><small>BARKODI</small><strong>{p.barcode}</strong></span></div></div></div>
      </section>
      <section className="panel stock-overview">
        <div className="section-title compact"><span><PackageCheck /></span><div><h2>Gjendja e stokut</h2><p>Në të gjitha magazinat</p></div></div>
        <div className="stock-numbers"><div><span>Stoku aktual</span><strong>{number(stock)}</strong><small>{p.unit}</small></div><div><span>I rezervuar</span><strong>{number(reserved)}</strong><small>{p.unit}</small></div><div><span>I disponueshëm</span><strong>{number(stock - reserved)}</strong><small>{p.unit}</small></div></div>
        <div className="stock-progress"><span style={{ width: `${Math.min(100, stock / Math.max(Number(p.minStock) * 3, 1) * 100)}%` }} /></div><small>Minimumi i përcaktuar: {number(p.minStock)} {p.unit}</small>
      </section>
    </div>
    <div className="detail-panels">
      <section className="panel detail-card"><h2>Çmimet, dogana dhe TVSH</h2><dl><div><dt>Çmimi i blerjes</dt><dd>{money(p.purchasePrice)}</dd></div><div><dt>Dogana e paguar</dt><dd>{money(customsDutyAmount)}</dd></div><div><dt>TVSH importi e paguar</dt><dd>{money(importVatAmount)}</dd></div><div><dt>Kosto reale</dt><dd>{money(landedCost)}</dd></div><div><dt>Çmimi i shitjes</dt><dd className="red-text">{money(p.sellingPrice)}</dd></div><div><dt>TVSH në shitje</dt><dd>{p.vatPercent ?? 18}%</dd></div></dl></section>
      <section className="panel detail-card"><h2>Specifikimet</h2><dl><div><dt>Marka</dt><dd>{p.brand ?? '—'}</dd></div><div><dt>Modeli</dt><dd>{p.model ?? '—'}</dd></div><div><dt>Njësia</dt><dd>{p.unit}</dd></div><div><dt>Çmimi me shumicë</dt><dd>{money(p.wholesalePrice ?? p.sellingPrice * .88)}</dd></div><div><dt>Marzhi real</dt><dd>{margin}%</dd></div></dl></section>
      <section className="panel detail-card"><h2>Vendndodhja</h2><div className="location-card"><MapPin /><div><strong>Magazina Qendrore</strong><span>Zona A · Rafti 04 · Bini 12</span></div></div><div className="location-card"><Building2 /><div><strong>Showroom & Depo</strong><span>Zona S · Rafti 02</span></div></div></section>
    </div>
    <section className="panel history-tabs"><div className="tabs"><button className="active"><History /> Historia e stokut</button><button><ShoppingBag /> Historia e shitjeve</button><button><Box /> Dokumentet</button></div><div className="history-empty"><History /><strong>Historia e produktit</strong><span>Lëvizjet shfaqen këtu sapo API të jetë lidhur me databazën.</span></div></section>
  </>;
}
