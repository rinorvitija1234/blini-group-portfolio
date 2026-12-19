import { useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link, useSearchParams } from 'react-router-dom';
import { Barcode, ChevronDown, Download, Eye, FileSpreadsheet, MoreHorizontal, Pencil, Plus, Printer, SlidersHorizontal, Trash2, Upload } from 'lucide-react';
import jsPDF from 'jspdf';
import { toast } from 'sonner';
import { api, money, number } from '../lib/api';
import { demoProducts } from '../lib/demo';
import { ConfirmDialog, DataTable, type Column, PageHeader, SearchBox, StatusBadge } from '../components/ui';
import { useAuth } from '../auth/AuthContext';

type Product = typeof demoProducts[number];
export default function ProductsPage() {
  const { demoMode } = useAuth();
  const [params] = useSearchParams(); const [search, setSearch] = useState(''); const [stock, setStock] = useState(params.get('stock') ?? 'all'); const [page, setPage] = useState(1); const [menu, setMenu] = useState<string | null>(null); const [deleting, setDeleting] = useState<Product | null>(null);
  const { data, isFetching, refetch } = useQuery({ queryKey: ['products', search, stock, page, demoMode], queryFn: async () => (await api.get('/products', { params: { search, stock: stock === 'all' ? undefined : stock, page } })).data, enabled: !demoMode, initialData: demoMode ? { items: demoProducts, total: demoProducts.length, page: 1, pages: 1 } : undefined });
  const rows = useMemo(() => (data?.items ?? []) as Product[], [data]);
  const columns: Column<Product>[] = [
    { key: 'product', label: 'PRODUKTI', render: p => <Link to={`/products/${p.id}`} className="product-cell"><span className="product-thumb"><PackageGlyph category={p.category} /></span><span><strong>{p.name}</strong><small>{p.barcode}</small></span></Link> },
    { key: 'sku', label: 'SKU', render: p => <code className="sku">{p.sku}</code> },
    { key: 'category', label: 'KATEGORIA', hideMobile: true },
    { key: 'price', label: 'ÇMIMI', align: 'right', render: p => <strong>{money(p.sellingPrice)}</strong> },
    { key: 'stock', label: 'STOKU', align: 'right', render: p => <div className="stock-cell"><strong className={p.currentStock <= p.minStock ? 'low-text' : ''}>{number(p.currentStock)} {p.unit}</strong><small>{number(p.reservedStock)} rezervuar</small></div> },
    { key: 'status', label: 'STATUSI', align: 'center', render: p => <StatusBadge value={p.currentStock <= 0 ? 'Pa stok' : p.currentStock <= p.minStock ? 'Stok i ulët' : p.status} /> },
    { key: 'actions', label: '', align: 'right', render: p => <div className="row-actions"><button className="icon-btn" onClick={() => setMenu(menu === p.id ? null : p.id)}><MoreHorizontal size={18} /></button>{menu === p.id && <div className="dropdown row-menu"><Link to={`/products/${p.id}`}><Eye size={16} />Shiko detajet</Link><Link to={`/products/${p.id}/edit`}><Pencil size={16} />Ndrysho</Link><button><Barcode size={16} />Printo barkodin</button><hr /><button className="danger-text" onClick={() => { setDeleting(p); setMenu(null); }}><Trash2 size={16} />Fshi produktin</button></div>}</div> },
  ];
  const exportExcel = async () => { const escape = (value: unknown) => `"${String(value ?? '').replaceAll('"', '""')}"`; const csv = ['Produkti,SKU,Barkodi,Kategoria,Çmimi,Stoku,Njësia', ...rows.map(p => [p.name, p.sku, p.barcode, p.category, p.sellingPrice, p.currentStock, p.unit].map(escape).join(','))].join('\r\n'); const url = URL.createObjectURL(new Blob([`\uFEFF${csv}`], { type: 'text/csv;charset=utf-8' })); const link = document.createElement('a'); link.href = url; link.download = `Blini-Produkte-${new Date().toISOString().slice(0, 10)}.csv`; link.click(); URL.revokeObjectURL(url); toast.success('Lista u eksportua në CSV të pajtueshëm me Excel.'); };
  const exportPdf = () => { const pdf = new jsPDF(); pdf.setFontSize(18); pdf.text('BLINI GROUP — Lista e produkteve', 14, 18); pdf.setFontSize(9); rows.forEach((p, i) => pdf.text(`${i + 1}. ${p.name} | ${p.sku} | ${money(p.sellingPrice)} | Stok: ${p.currentStock}`, 14, 30 + i * 7)); pdf.save('Blini-Produkte.pdf'); toast.success('PDF u krijua.'); };
  const remove = async () => { if (!deleting) return; try { if (!demoMode) await api.delete(`/products/${deleting.id}`); toast.success('Produkti u hoq.'); setDeleting(null); refetch(); } catch { toast.error('Produkti ka histori dhe nuk mund të fshihet.'); } };
  return <><PageHeader eyebrow="INVENTARI" title="Produktet" description={`${number(data?.total ?? rows.length)} produkte në katalog`} actions={<><div className="split-button"><button className="btn btn-ghost" onClick={exportExcel}><Download size={17} /> Eksporto</button><button className="btn btn-ghost split-caret" onClick={exportPdf}><ChevronDown size={16} /></button></div><Link className="btn btn-primary" to="/products/new"><Plus size={18} /> Shto produkt</Link></>} />
    <section className="panel list-panel"><div className="table-toolbar"><SearchBox value={search} onChange={setSearch} placeholder="Kërko sipas emrit, SKU ose barkodit…" /><div className="toolbar-actions"><select value={stock} onChange={e => setStock(e.target.value)}><option value="all">Të gjitha gjendjet</option><option value="low">Stok i ulët</option><option value="out">Pa stok</option></select><button className="btn btn-ghost"><SlidersHorizontal size={17} /> Filtra</button><button className="icon-btn" title="Importo CSV/Excel"><Upload size={18} /></button><button className="icon-btn" title="Printo" onClick={() => window.print()}><Printer size={18} /></button><button className="icon-btn" title="Excel" onClick={exportExcel}><FileSpreadsheet size={18} /></button></div></div><DataTable columns={columns} rows={rows} loading={isFetching && !rows.length} page={data?.page} pages={data?.pages} onPage={setPage} /><div className="table-summary"><span>Po shfaqen {rows.length} nga {number(data?.total ?? rows.length)} produkte</span><span><i className="legend-dot red" /> Stok i ulët <i className="legend-dot gray" /> Joaktiv</span></div></section>
    <ConfirmDialog open={!!deleting} title="Fshini produktin?" message={`Produkti “${deleting?.name}” do të hiqet nga katalogu. Produktet me histori shitjesh nuk mund të fshihen.`} onClose={() => setDeleting(null)} onConfirm={remove} />
  </>;
}

function PackageGlyph({ category }: { category: string }) { return category?.includes('Sanitari') ? <span>WC</span> : category?.includes('HPL') ? <span>HPL</span> : category?.includes('SPC') ? <span>SPC</span> : <span>BG</span>; }
