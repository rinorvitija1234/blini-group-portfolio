import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { useQuery } from '@tanstack/react-query';
import JsBarcode from 'jsbarcode';
import { Barcode, Banknote, CheckCircle2, CreditCard, FileText, Minus, PackageCheck, Plus, Printer, RotateCcw, ScanLine, Search, ShoppingCart, Trash2, UserRound, Warehouse } from 'lucide-react';
import { toast } from 'sonner';
import { useAuth } from '../auth/AuthContext';
import { Modal, PageHeader } from '../components/ui';
import { api, errorMessage, money, number } from '../lib/api';
import { demoCustomers, demoProducts } from '../lib/demo';

type ScanProduct = {
  id: string; name: string; sku: string; barcode: string; unit: string; sellingPrice: number;
  discountPrice?: number | null; vatPercent?: number; availableStock: number; category?: string;
};
type CartLine = ScanProduct & { quantity: number; discountPercent: number };
type CompanyProfile = { name: string; businessNumber: string; fiscalNumber: string; vatNumber: string; address: string; phone1: string; phone2: string };
type Receipt = { id?: string; number: string; customer: { name: string; businessNumber?: string; vatNumber?: string; address?: string; city?: string }; company: CompanyProfile; paymentMethod: string; paidAmount: number; lines: CartLine[]; date: Date };

const scanProducts: ScanProduct[] = demoProducts.map(p => ({ ...p, vatPercent: 18 }));

export default function PointOfSalePage() {
  const { demoMode } = useAuth();
  const [tab, setTab] = useState<'sale' | 'labels'>('sale');
  const [barcode, setBarcode] = useState(''); const [cart, setCart] = useState<CartLine[]>([]); const [scanning, setScanning] = useState(false);
  const [customerId, setCustomerId] = useState(''); const [warehouseId, setWarehouseId] = useState('');
  const [paymentMethod, setPaymentMethod] = useState('Cash'); const [paidAmount, setPaidAmount] = useState(0); const [busy, setBusy] = useState(false); const [receipt, setReceipt] = useState<Receipt | null>(null);
  const [labelProductId, setLabelProductId] = useState(scanProducts[0].id); const [labelCount, setLabelCount] = useState(1);
  const scanInput = useRef<HTMLInputElement>(null);
  const customerQuery = useQuery({ queryKey: ['pos-customers', demoMode], queryFn: async () => (await api.get('/customers')).data, enabled: !demoMode, initialData: demoMode ? demoCustomers : undefined });
  const warehouseQuery = useQuery({ queryKey: ['pos-warehouses', demoMode], queryFn: async () => (await api.get('/warehouses')).data, enabled: !demoMode, initialData: demoMode ? [{ id: 'w1', name: 'Magazina Qendrore' }, { id: 'w2', name: 'Showroom & Depo' }] : undefined });
  const catalogQuery = useQuery({ queryKey: ['pos-catalog', demoMode], queryFn: async () => (await api.get('/products', { params: { pageSize: 100 } })).data.items, enabled: !demoMode, initialData: demoMode ? scanProducts : undefined });
  const companyQuery = useQuery({ queryKey: ['company-profile', demoMode], queryFn: async () => (await api.get('/system/company')).data, enabled: !demoMode, initialData: demoMode ? { name: 'Blini Group Demo', businessNumber: 'DEMO', fiscalNumber: 'DEMO', vatNumber: 'DEMO', address: 'Demo', phone1: '', phone2: '' } : undefined });
  const customers = customerQuery.data ?? []; const warehouses = warehouseQuery.data ?? [];
  const catalog: ScanProduct[] = (catalogQuery.data ?? []).map((p: ScanProduct & { currentStock?: number; reservedStock?: number }) => ({ ...p, availableStock: Number(p.availableStock ?? Number(p.currentStock ?? 0) - Number(p.reservedStock ?? 0)), sellingPrice: Number(p.sellingPrice), vatPercent: Number(p.vatPercent ?? 18) }));
  const backendUnavailable = !demoMode && (customerQuery.isError || warehouseQuery.isError || catalogQuery.isError || companyQuery.isError);
  useEffect(() => { if (!customerId && customers.length) setCustomerId(customers[0].id); }, [customers, customerId]);
  useEffect(() => { if (!warehouseId && warehouses.length) setWarehouseId(warehouses[0].id); }, [warehouses, warehouseId]);
  useEffect(() => { if (tab === 'sale') scanInput.current?.focus(); }, [tab, cart.length]);

  const subtotal = useMemo(() => cart.reduce((sum, x) => sum + x.quantity * Number(x.discountPrice || x.sellingPrice), 0), [cart]);
  const discount = useMemo(() => cart.reduce((sum, x) => sum + x.quantity * Number(x.discountPrice || x.sellingPrice) * x.discountPercent / 100, 0), [cart]);
  const vat = useMemo(() => cart.reduce((sum, x) => { const base = x.quantity * Number(x.discountPrice || x.sellingPrice) * (1 - x.discountPercent / 100); return sum + base * Number(x.vatPercent ?? 18) / 100; }, 0), [cart]);
  const total = subtotal - discount + vat;
  useEffect(() => { if (paymentMethod === 'Cash') setPaidAmount(Number(total.toFixed(2))); }, [total, paymentMethod]);

  const addProduct = (product: ScanProduct) => {
    setCart(lines => {
      const existing = lines.find(x => x.id === product.id);
      if (existing && existing.quantity + 1 > Number(product.availableStock)) { toast.error('Nuk ka stok të mjaftueshëm për këtë produkt.'); return lines; }
      return existing ? lines.map(x => x.id === product.id ? { ...x, quantity: x.quantity + 1 } : x) : [...lines, { ...product, quantity: 1, discountPercent: 0 }];
    });
    toast.success(`${product.name} u shtua`, { duration: 1100 });
  };

  const scan = async (event?: FormEvent) => {
    event?.preventDefault(); const code = barcode.trim(); if (!code || scanning) return;
    setScanning(true);
    try {
      let product: ScanProduct | undefined;
      if (!demoMode) product = (await api.get(`/products/barcode/${encodeURIComponent(code)}`, { params: { warehouseId } })).data;
      else product = scanProducts.find(x => x.barcode === code || x.sku.toLowerCase() === code.toLowerCase());
      if (!product) throw new Error('Nuk u gjet produkt me këtë barkod.');
      addProduct({ ...product, availableStock: Number(product.availableStock), sellingPrice: Number(product.sellingPrice), vatPercent: Number(product.vatPercent ?? 18) });
      setBarcode('');
    } catch (err) {
      const fallback = demoMode ? scanProducts.find(x => x.barcode === code || x.sku.toLowerCase() === code.toLowerCase()) : undefined;
      if (fallback) { addProduct(fallback); setBarcode(''); }
      else { toast.error(errorMessage(err)); setBarcode(''); }
    } finally { setScanning(false); requestAnimationFrame(() => scanInput.current?.focus()); }
  };

  const setQuantity = (id: string, next: number) => setCart(lines => lines.flatMap(x => x.id !== id ? [x] : next <= 0 ? [] : [{ ...x, quantity: Math.min(next, Number(x.availableStock)) }]));
  const completeSale = async () => {
    if (backendUnavailable) return toast.error('API/PostgreSQL nuk është i disponueshëm. Shitja u bllokua për siguri.');
    if (!cart.length) return toast.error('Skanoni të paktën një produkt.');
    if (!customerId || !warehouseId) return toast.error('Zgjidhni klientin dhe magazinën.');
    setBusy(true);
    try {
      let invoice: { id?: string; number: string } = { number: `INV-DEMO-${Date.now().toString().slice(-6)}` };
      if (!demoMode) {
        const { data } = await api.post('/invoices', { customerId, warehouseId, paymentMethod, paidAmount: Math.min(paidAmount, total), dueAt: new Date().toISOString(), issue: true, notes: 'Shitje me skaner barkodi', items: cart.map(x => ({ productId: x.id, quantity: x.quantity, unitPrice: Number(x.discountPrice || x.sellingPrice), discountPercent: x.discountPercent, vatPercent: x.vatPercent ?? 18 })) });
        invoice = data;
      }
      const customer = customers.find((x: { id: string }) => x.id === customerId);
      setReceipt({ ...invoice, customer: customer ?? { name: 'Klient' }, company: companyQuery.data!, paymentMethod, paidAmount: Math.min(paidAmount, total), lines: cart, date: new Date() });
      toast.success(`Fatura ${invoice.number} u lëshua me sukses.`); setCart([]); setBarcode('');
    } catch (err) { toast.error(errorMessage(err)); } finally { setBusy(false); }
  };

  const labelProduct = catalog.find(x => x.id === labelProductId) ?? catalog[0];
  useEffect(() => { if (catalog.length && !catalog.some(x => x.id === labelProductId)) setLabelProductId(catalog[0].id); }, [catalog, labelProductId]);
  return <><PageHeader eyebrow="SHITJE & BARKODE" title="Shitje me skaner" description="Skanoni produktet, llogaritni totalin dhe lëshoni faturën menjëherë." actions={<div className="pos-tabs"><button className={tab === 'sale' ? 'active' : ''} onClick={() => setTab('sale')}><ShoppingCart /> Shitje</button><button className={tab === 'labels' ? 'active' : ''} onClick={() => setTab('labels')}><Barcode /> Etiketa barkodi</button></div>} />
    {backendUnavailable && <div className="system-offline"><strong>Sistemi nuk është gati për shitje.</strong><span>Lidhja me API/PostgreSQL mungon. Asnjë faturë nuk mund të lëshohet derisa lidhja të rikthehet.</span></div>}
    {tab === 'sale' ? <div className="pos-layout"><section className="pos-main">
      <div className="panel scanner-panel"><div className="scanner-title"><span><ScanLine /></span><div><h2>Skano barkodin</h2><p>Skaneri USB/Bluetooth shkruan kodin dhe shtyp Enter automatikisht.</p></div><i className="scanner-live"><em /> {backendUnavailable ? 'JASHTË LINJE' : 'SKANERI AKTIV'}</i></div><form className="scan-form" onSubmit={scan}><Barcode /><input ref={scanInput} disabled={backendUnavailable} value={barcode} onChange={e => setBarcode(e.target.value)} placeholder="Skano ose shkruaj barkodin / SKU…" autoComplete="off" /><button disabled={scanning || backendUnavailable}>{scanning ? 'Duke kërkuar…' : <><Search /> Gjej produktin</>}</button></form>{demoMode && <div className="demo-barcodes"><span>Provo:</span>{scanProducts.slice(0, 4).map(p => <button key={p.id} onClick={() => { setBarcode(p.barcode); requestAnimationFrame(() => scanInput.current?.focus()); }}>{p.barcode}</button>)}</div>}</div>
      <div className="panel cart-panel"><div className="cart-head"><div><ShoppingCart /><span><strong>Produktet e skanuara</strong><small>{cart.reduce((a, x) => a + x.quantity, 0)} artikuj</small></span></div>{cart.length > 0 && <button onClick={() => setCart([])}><RotateCcw /> Pastro listën</button>}</div>{cart.length ? <div className="pos-cart-table"><div className="pos-cart-labels"><span>PRODUKTI</span><span>ÇMIMI</span><span>SASIA</span><span>TVSH</span><span>TOTALI</span><span /></div>{cart.map(line => { const lineBase = line.quantity * Number(line.discountPrice || line.sellingPrice) * (1 - line.discountPercent / 100); return <div className="pos-cart-row" key={line.id}><div className="pos-product"><span><PackageCheck /></span><div><strong>{line.name}</strong><small>{line.sku} · {line.barcode}</small><em>{number(line.availableStock)} {line.unit} në dispozicion</em></div></div><strong>{money(line.discountPrice || line.sellingPrice)}</strong><div className="qty-control"><button onClick={() => setQuantity(line.id, line.quantity - 1)}><Minus /></button><input value={line.quantity} onChange={e => setQuantity(line.id, Number(e.target.value))} type="number" min="1" /><button onClick={() => setQuantity(line.id, line.quantity + 1)}><Plus /></button></div><span>{line.vatPercent ?? 18}%</span><strong>{money(lineBase * (1 + Number(line.vatPercent ?? 18) / 100))}</strong><button className="remove-line" onClick={() => setQuantity(line.id, 0)}><Trash2 /></button></div>})}</div> : <div className="empty-cart"><span><ScanLine /></span><strong>Nuk ka produkte të skanuara</strong><p>Skano barkodin e produktit të parë për të filluar shitjen.</p></div>}</div>
    </section><aside className="pos-side"><div className="panel checkout-card"><div className="checkout-head"><FileText /><div><h2>Detajet e faturës</h2><p>Plotësoni klientin dhe pagesën.</p></div></div><label className="field"><span>Klienti *</span><div className="input-icon compact"><UserRound /><select value={customerId} onChange={e => setCustomerId(e.target.value)}>{customers.map((x: { id: string; name: string }) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></div></label><label className="field"><span>Magazina *</span><div className="input-icon compact"><Warehouse /><select value={warehouseId} onChange={e => setWarehouseId(e.target.value)}>{warehouses.map((x: { id: string; name: string }) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></div></label><div className="payment-choice"><span>Mënyra e pagesës</span><div>{[{ id: 'Cash', icon: Banknote, label: 'Cash' }, { id: 'Card', icon: CreditCard, label: 'Kartelë' }, { id: 'Bank transfer', icon: FileText, label: 'Bankë' }].map(x => <button key={x.id} className={paymentMethod === x.id ? 'active' : ''} onClick={() => setPaymentMethod(x.id)}><x.icon />{x.label}</button>)}</div></div><label className="field"><span>Shuma e paguar</span><div className="money-input"><i>€</i><input type="number" min="0" step="0.01" value={paidAmount} onChange={e => setPaidAmount(Number(e.target.value))} /></div></label><div className="checkout-totals"><div><span>Nëntotali</span><strong>{money(subtotal)}</strong></div><div><span>Zbritja</span><strong>− {money(discount)}</strong></div><div><span>TVSH</span><strong>{money(vat)}</strong></div><div className="checkout-grand"><span>TOTALI</span><strong>{money(total)}</strong></div><div><span>Mbetet për pagesë</span><strong className={total - paidAmount > .001 ? 'red-text' : 'positive'}>{money(Math.max(0, total - paidAmount))}</strong></div></div><button className="complete-sale" disabled={!cart.length || busy} onClick={completeSale}>{busy ? 'Duke lëshuar faturën…' : <><CheckCircle2 /> Lësho faturën</>}</button><small className="checkout-note">Stoku zbritet automatikisht pas lëshimit të faturës.</small></div></aside></div> :
    <div className="label-layout"><section className="panel label-settings"><div className="checkout-head"><Barcode /><div><h2>Printimi i etiketave</h2><p>Zgjidhni produktin dhe numrin e kopjeve.</p></div></div><label className="field"><span>Produkti</span><select value={labelProductId} disabled={!catalog.length} onChange={e => setLabelProductId(e.target.value)}>{catalog.map(p => <option value={p.id} key={p.id}>{p.name} — {p.sku}</option>)}</select></label><label className="field"><span>Numri i etiketave</span><input type="number" min="1" max="100" value={labelCount} onChange={e => setLabelCount(Math.max(1, Math.min(100, Number(e.target.value))))} /></label><div className="label-size"><span>Madhësia</span><button className="active">50 × 30 mm</button><button>60 × 40 mm</button></div><button className="btn btn-primary full-btn" disabled={!labelProduct} onClick={() => window.print()}><Printer /> Printo {labelCount} etiketa</button></section><section className="panel label-preview-panel"><div className="label-preview-head"><div><h2>Parapamja e printimit</h2><p>{labelCount} etiketa · 50 × 30 mm</p></div><Printer /></div><div className="barcode-sheet">{labelProduct && Array.from({ length: labelCount }).map((_, i) => <ProductLabel product={labelProduct} key={i} />)}</div></section></div>}
    <Modal open={!!receipt} onClose={() => setReceipt(null)} title="Fatura u lëshua" description="Shitja dhe lëvizja e stokut u regjistruan." wide>{receipt && <ReceiptView receipt={receipt} total={receipt.lines.reduce((sum, x) => { const base = x.quantity * Number(x.discountPrice || x.sellingPrice) * (1 - x.discountPercent / 100); return sum + base * (1 + Number(x.vatPercent ?? 18) / 100); }, 0)} />}<div className="modal-actions receipt-actions"><button className="btn btn-ghost" onClick={() => setReceipt(null)}>Shitje e re</button><button className="btn btn-primary" onClick={() => window.print()}><Printer /> Printo faturën</button></div></Modal>
  </>;
}

function ProductLabel({ product }: { product: ScanProduct }) {
  const ref = useRef<SVGSVGElement>(null);
  useEffect(() => { if (!ref.current) return; try { JsBarcode(ref.current, product.barcode, { format: /^\d{13}$/.test(product.barcode) ? 'EAN13' : 'CODE128', displayValue: true, fontSize: 11, height: 34, margin: 3, width: 1.35 }); } catch { JsBarcode(ref.current, product.barcode, { format: 'CODE128', height: 34, margin: 3, width: 1.35 }); } }, [product.barcode]);
  return <div className="product-label"><strong>BLINI GROUP</strong><span>{product.name}</span><svg ref={ref} /><div><small>{product.sku}</small><b>{money(product.sellingPrice)}</b></div></div>;
}

function ReceiptView({ receipt, total }: { receipt: Receipt; total: number }) {
  const subtotal = receipt.lines.reduce((sum, x) => sum + x.quantity * Number(x.discountPrice || x.sellingPrice), 0); const vat = total - subtotal;
  return <div className="pos-receipt"><div className="receipt-brand"><div className="brand-symbol"><span>B</span><span>G</span></div><div><strong>{receipt.company.name}</strong><small>NUI {receipt.company.businessNumber} · NF {receipt.company.fiscalNumber} · TVSH {receipt.company.vatNumber}</small></div></div><div className="receipt-company-address">{receipt.company.address} · {receipt.company.phone1} · {receipt.company.phone2}</div><h2>FATURË TATIMORE · JO FISKALE</h2><div className="receipt-meta"><span>Nr. <strong>{receipt.number}</strong></span><span>Data e furnizimit: {receipt.date.toLocaleString('sq-AL')}</span><span>Klienti: <strong>{receipt.customer.name}</strong>{receipt.customer.businessNumber && ` · NUI ${receipt.customer.businessNumber}`}{receipt.customer.vatNumber && ` · TVSH ${receipt.customer.vatNumber}`}</span></div><table><thead><tr><th>Produkti / natyra e mallit</th><th>Sasia</th><th>Çmimi</th><th>TVSH</th><th>Totali</th></tr></thead><tbody>{receipt.lines.map(x => <tr key={x.id}><td>{x.name}<small>{x.sku}</small></td><td>{number(x.quantity)} {x.unit}</td><td>{money(x.discountPrice || x.sellingPrice)}</td><td>{x.vatPercent ?? 18}%</td><td>{money(x.quantity * Number(x.discountPrice || x.sellingPrice) * (1 + Number(x.vatPercent ?? 18) / 100))}</td></tr>)}</tbody></table><div className="receipt-total"><div><span>Nëntotali</span><strong>{money(subtotal)}</strong></div><div><span>TVSH</span><strong>{money(vat)}</strong></div><div><span>TOTALI</span><strong>{money(total)}</strong></div><div><span>Paguar — {receipt.paymentMethod}</span><strong>{money(receipt.paidAmount)}</strong></div><div><span>Mbetet</span><strong>{money(Math.max(0, total - receipt.paidAmount))}</strong></div></div><div className="invoice-sign"><div>Klienti / Nënshkrimi</div><div>Shitësi / Nënshkrimi</div></div><div className="receipt-thanks">Faleminderit për besimin!</div><div className="receipt-contact">Ky dokument nuk zëvendëson kuponin/faturën fiskale të certifikuar.</div></div>;
}
