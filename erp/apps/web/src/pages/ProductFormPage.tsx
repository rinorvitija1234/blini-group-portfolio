import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Barcode, ImagePlus, Info, Package, Save, Sparkles, UploadCloud } from 'lucide-react';
import { toast } from 'sonner';
import { api, errorMessage } from '../lib/api';
import { demoProducts } from '../lib/demo';
import { PageHeader } from '../components/ui';
import { useQuery } from '@tanstack/react-query';
import { useAuth } from '../auth/AuthContext';

const seedCategories = [
  { id: 'c-spc', name: 'Panele SPC' },
  { id: 'c-hpl', name: 'Panele HPL' },
  { id: 'c-san', name: 'Sanitari Inteligjent' },
  { id: 'c-dec', name: 'Panele Dekorative' },
  { id: 'c-aks', name: 'Aksesorë' },
];

const empty = {
  name: '',
  sku: '',
  barcode: '',
  categoryId: '',
  brand: '',
  model: '',
  description: '',
  unit: 'copë',
  purchasePrice: 0,
  customsDutyAmount: 0,
  importVatAmount: 0,
  sellingPrice: 0,
  wholesalePrice: 0,
  discountPrice: 0,
  vatPercent: 18,
  minStock: 0,
  maxStock: 0,
  status: 'Active',
};

type ProductForm = typeof empty;
type MoneyKey = 'purchasePrice' | 'customsDutyAmount' | 'importVatAmount' | 'sellingPrice' | 'wholesalePrice' | 'discountPrice';

export default function ProductFormPage() {
  const { demoMode } = useAuth();
  const { id } = useParams();
  const navigate = useNavigate();
  const [form, setForm] = useState<ProductForm>(empty);
  const [busy, setBusy] = useState(false);

  const { data: categories = [] } = useQuery<Array<{ id: string; name: string }>>({
    queryKey: ['product-form-categories', demoMode],
    queryFn: async () => (await api.get('/categories')).data,
    enabled: !demoMode,
    initialData: demoMode ? seedCategories : undefined,
  });

  useEffect(() => {
    if (!form.categoryId && categories.length) setForm(x => ({ ...x, categoryId: categories[0].id }));
  }, [categories, form.categoryId]);

  useEffect(() => {
    if (!id) return;
    const demo = demoMode ? demoProducts.find(x => x.id === id) : undefined;
    if (demo) {
      setForm({
        ...empty,
        ...demo,
        customsDutyAmount: Number((demo as unknown as Partial<ProductForm>).customsDutyAmount ?? 0),
        importVatAmount: Number((demo as unknown as Partial<ProductForm>).importVatAmount ?? 0),
        categoryId: categories.find(c => c.name === demo.category)?.id ?? categories[0]?.id ?? '',
      });
    } else {
      api.get(`/products/${id}`)
        .then(({ data }) => setForm({ ...empty, ...data }))
        .catch(() => toast.error('Produkti nuk u gjet.'));
    }
  }, [id, demoMode, categories]);

  const set = (key: keyof ProductForm, value: string | number) => setForm(f => ({ ...f, [key]: value }));
  const money = (key: MoneyKey, label: string, required = false) => (
    <label className="field" key={key}>
      <span>{label}{required ? ' *' : ''}</span>
      <div className="money-input">
        <i>€</i>
        <input type="number" min="0" step="0.01" value={String(form[key])} onChange={e => set(key, Number(e.target.value))} />
      </div>
    </label>
  );

  const landedCost = Number(form.purchasePrice) + Number(form.customsDutyAmount) + Number(form.importVatAmount);
  const margin = Number(form.sellingPrice) ? ((Number(form.sellingPrice) - landedCost) / Number(form.sellingPrice) * 100).toFixed(1) : '0.0';

  const submit = async (e: FormEvent) => {
    e.preventDefault();
    if (!form.categoryId) return toast.error('Zgjidhni kategorinë.');
    if (Number(form.sellingPrice) < landedCost) {
      toast.error('Çmimi i shitjes është më i ulët se kostoja reale me doganë dhe TVSH importi.');
      return;
    }

    setBusy(true);
    try {
      if (!demoMode) {
        if (!id) await api.post('/products', form);
        else await api.put(`/products/${id}`, form);
      }
      toast.success(demoMode ? (id ? 'Produkti demo u përditësua.' : 'Produkti demo u krijua.') : (id ? 'Produkti u përditësua.' : 'Produkti u krijua me sukses.'));
      navigate('/products');
    } catch (err) {
      toast.error(errorMessage(err));
    } finally {
      setBusy(false);
    }
  };

  return <form onSubmit={submit}>
    <PageHeader eyebrow="PRODUKTET" title={id ? 'Ndrysho produktin' : 'Shto produkt të ri'} description="Plotësoni të dhënat e produktit, çmimet, doganën, TVSH-në dhe kufijtë e stokut." actions={<><button type="button" className="btn btn-ghost" onClick={() => navigate(-1)}><ArrowLeft size={17} /> Anulo</button><button className="btn btn-primary" disabled={busy}><Save size={17} /> {busy ? 'Duke ruajtur…' : 'Ruaj produktin'}</button></>} />
    <div className="form-layout">
      <div className="form-main">
        <section className="panel form-section">
          <div className="section-title"><span><Package size={20} /></span><div><h2>Informacioni bazë</h2><p>Emri, kategoria dhe përshkrimi i produktit.</p></div></div>
          <div className="form-grid two"><label className="field full"><span>Emri i produktit *</span><input required value={form.name} onChange={e => set('name', e.target.value)} placeholder="p.sh. Panel SPC Calacatta Gold 4mm" /></label><label className="field"><span>Kategoria *</span><select value={form.categoryId} onChange={e => set('categoryId', e.target.value)}>{categories.map(c => <option value={c.id} key={c.id}>{c.name}</option>)}</select></label><label className="field"><span>Nënkategoria</span><select><option>Zgjidhni nënkategorinë</option></select></label><label className="field"><span>Marka</span><input value={form.brand} onChange={e => set('brand', e.target.value)} placeholder="Blini, Fundermax…" /></label><label className="field"><span>Modeli</span><input value={form.model} onChange={e => set('model', e.target.value)} /></label><label className="field full"><span>Përshkrimi</span><textarea rows={4} value={form.description} onChange={e => set('description', e.target.value)} placeholder="Specifikimet dhe përdorimi i produktit…" /></label></div>
        </section>

        <section className="panel form-section">
          <div className="section-title"><span><Barcode size={20} /></span><div><h2>Identifikimi</h2><p>Kodet unike për katalog dhe skaner.</p></div></div>
          <div className="form-grid two"><label className="field"><span>SKU</span><div className="input-action"><input value={form.sku} onChange={e => set('sku', e.target.value)} placeholder="Gjenerohet automatikisht" /><button type="button" onClick={() => set('sku', `BG-${Date.now().toString().slice(-6)}`)}><Sparkles size={16} /> Gjenero</button></div></label><label className="field"><span>Barkodi EAN-13</span><div className="input-action"><input value={form.barcode} onChange={e => set('barcode', e.target.value)} placeholder="Gjenerohet automatikisht" /><button type="button" onClick={() => set('barcode', `3831${Math.floor(Math.random() * 1e9)}`.slice(0, 13))}><Barcode size={16} /> Gjenero</button></div></label><label className="field"><span>Njësia e matjes *</span><select value={form.unit} onChange={e => set('unit', e.target.value)}><option>copë</option><option>m²</option><option>pllakë</option><option>set</option><option>kg</option><option>metër</option></select></label><label className="field"><span>Statusi</span><select value={form.status} onChange={e => set('status', e.target.value)}><option>Active</option><option>Inactive</option><option>Discontinued</option></select></label></div>
        </section>

        <section className="panel form-section">
          <div className="section-title"><span>€</span><div><h2>Çmimet, TVSH dhe dogana</h2><p>Kostoja e blerjes, dogana e paguar për produkt, TVSH importi dhe çmimet e shitjes.</p></div></div>
          <div className="form-grid three">
            {money('purchasePrice', 'Çmimi i blerjes', true)}
            {money('customsDutyAmount', 'Dogana e paguar për produkt')}
            {money('importVatAmount', 'TVSH importi e paguar për produkt')}
            {money('sellingPrice', 'Çmimi i shitjes', true)}
            {money('wholesalePrice', 'Çmimi me shumicë')}
            {money('discountPrice', 'Çmimi me zbritje')}
            <label className="field"><span>TVSH në shitje</span><select value={form.vatPercent} onChange={e => set('vatPercent', Number(e.target.value))}><option value={18}>18%</option><option value={8}>8%</option><option value={0}>0%</option></select></label>
            <div className="product-tax-summary"><span>Kosto reale e produktit</span><strong>{landedCost.toLocaleString('de-DE', { style: 'currency', currency: 'EUR' })}</strong><small>Blerje + doganë + TVSH importi</small></div>
            <div className="margin-card"><span>Marzhi i fitimit</span><strong>{margin}%</strong><small>Llogaritur nga kostoja reale</small></div>
          </div>
        </section>

        <section className="panel form-section">
          <div className="section-title"><span><Info size={20} /></span><div><h2>Kufijtë e stokut</h2><p>Përdoren për alarmet dhe planifikimin e furnizimit.</p></div></div>
          <div className="form-grid two"><label className="field"><span>Stoku minimal</span><input type="number" min="0" value={form.minStock} onChange={e => set('minStock', Number(e.target.value))} /></label><label className="field"><span>Stoku maksimal</span><input type="number" min="0" value={form.maxStock} onChange={e => set('maxStock', Number(e.target.value))} /></label></div>
        </section>
      </div>

      <aside className="form-aside">
        <section className="panel upload-card"><div className="section-title compact"><span><ImagePlus size={20} /></span><div><h2>Fotografitë</h2><p>PNG, JPG ose WebP</p></div></div><button type="button" className="dropzone"><UploadCloud size={28} /><strong>Ngarkoni fotografi</strong><span>ose tërhiqni skedarët këtu</span><small>Maksimumi 8 MB</small></button></section>
        <section className="panel form-tip"><Info size={19} /><div><strong>Këshillë</strong><p>Te dogana vendose shumën që i takon atij produkti. Nëse dogana është për gjithë kamionin/kontejnerin, ndahet proporcionalisht në produkte.</p></div></section>
      </aside>
    </div>
  </form>;
}
