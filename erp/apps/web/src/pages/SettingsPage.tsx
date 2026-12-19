import { useState, type FormEvent } from 'react';
import { Bell, Building2, Calculator, Check, ChevronRight, Coins, CreditCard, DatabaseBackup, FileCheck2, FileText, ImagePlus, Lock, Percent, Save, ShieldCheck, Ship, UploadCloud, Warehouse } from 'lucide-react';
import { toast } from 'sonner';
import { PageHeader } from '../components/ui';

const tabs = [
  { id: 'company', label: 'Profili i kompanisë', icon: Building2 },
  { id: 'invoice', label: 'Konfigurimi i faturave', icon: FileText },
  { id: 'tax', label: 'TVSH, dogana & valuta', icon: Coins },
  { id: 'payments', label: 'Mënyrat e pagesës', icon: CreditCard },
  { id: 'warehouse', label: 'Konfigurimi i magazinave', icon: Warehouse },
  { id: 'notifications', label: 'Njoftimet', icon: Bell },
  { id: 'security', label: 'Siguria', icon: ShieldCheck },
  { id: 'backup', label: 'Rezervimi i të dhënave', icon: DatabaseBackup },
];

export default function SettingsPage({ companyOnly = false }: { companyOnly?: boolean }) {
  const [tab, setTab] = useState(companyOnly ? 'company' : 'company');
  const [saved, setSaved] = useState(false);
  const submit = (e: FormEvent) => {
    e.preventDefault();
    setSaved(true);
    toast.success('Konfigurimet u ruajtën.');
    setTimeout(() => setSaved(false), 1800);
  };

  return <>
    <PageHeader eyebrow="ADMINISTRIMI" title={companyOnly ? 'Profili i kompanisë' : 'Konfigurimet'} description="Personalizoni kompaninë, dokumentet, sigurinë dhe njoftimet." />
    <div className="settings-layout">
      {!companyOnly && <aside className="panel settings-nav">{tabs.map(x => <button className={tab === x.id ? 'active' : ''} onClick={() => setTab(x.id)} key={x.id}><x.icon size={18} /><span>{x.label}</span><ChevronRight size={16} /></button>)}</aside>}
      <form className="panel settings-content" onSubmit={submit}>
        {tab === 'company' && <CompanySettings />}
        {tab === 'invoice' && <InvoiceSettings />}
        {tab === 'tax' && <TaxAndCustomsSettings />}
        {tab === 'payments' && <PaymentSettings />}
        {tab === 'notifications' && <NotificationSettings />}
        {tab === 'security' && <SecuritySettings />}
        {tab === 'backup' && <BackupSettings />}
        {!['company', 'invoice', 'tax', 'payments', 'notifications', 'security', 'backup'].includes(tab) && <WarehouseSettings />}
        <div className="settings-actions"><button className="btn btn-primary"><Save size={17} /> {saved ? <><Check size={17} /> U ruajt</> : 'Ruaj ndryshimet'}</button></div>
      </form>
    </div>
  </>;
}

function CompanySettings() {
  return <>
    <div className="settings-head"><div><h2>Profili i kompanisë</h2><p>Këto të dhëna shfaqen në fatura dhe dokumente zyrtare.</p></div></div>
    <div className="logo-setting"><div className="logo-preview"><div className="brand-symbol large"><span>B</span><span>G</span></div></div><div><strong>Logoja e kompanisë</strong><p>PNG ose SVG, së paku 400×120 px.</p><button type="button" className="btn btn-ghost"><ImagePlus size={17} /> Ndrysho logon</button></div></div>
    <div className="form-grid two"><label className="field full"><span>Emri ligjor i kompanisë</span><input defaultValue="Blini Group Demo" /></label><label className="field"><span>Numri i biznesit</span><input defaultValue="DEMO" /></label><label className="field"><span>Numri fiskal / TVSH</span><input defaultValue="DEMO" /></label><label className="field full"><span>Adresa</span><input defaultValue="Demo" /></label><label className="field"><span>Telefoni primar</span><input defaultValue="—" /></label><label className="field"><span>Telefoni sekondar</span><input defaultValue="—" /></label><label className="field"><span>Email</span><input type="email" defaultValue="demo@example.com" /></label><label className="field"><span>Faqja e internetit</span><input defaultValue="example.com" /></label></div>
  </>;
}

function InvoiceSettings() {
  return <>
    <div className="settings-head"><div><h2>Konfigurimi i faturave</h2><p>Numërimi, afatet dhe përmbajtja standarde.</p></div></div>
    <div className="form-grid two"><label className="field"><span>Prefiksi i faturës</span><input defaultValue="INV" /></label><label className="field"><span>Numri i radhës</span><input type="number" defaultValue="1" /></label><label className="field"><span>Afati standard i pagesës</span><select defaultValue="30"><option value="0">Menjëherë</option><option value="15">15 ditë</option><option value="30">30 ditë</option></select></label><label className="field"><span>Gjuha e faturës</span><select><option>Shqip</option><option>English</option></select></label><label className="field full"><span>Shënimi standard</span><textarea rows={4} defaultValue="Ju faleminderit për besimin! Malli i shitur mbetet pronë e Blini Group deri në pagesën e plotë." /></label></div>
    <div className="toggle-list"><Toggle label="Shfaq logon" checked /><Toggle label="Shfaq zonën e nënshkrimit" checked /><Toggle label="Gjenero kod QR" /><Toggle label="Dërgo faturën automatikisht me email" /></div>
  </>;
}

function TaxAndCustomsSettings() {
  return <>
    <div className="settings-head"><div><h2>TVSH, dogana dhe valuta</h2><p>Rregullat financiare bazë për shitje, import dhe llogaritjen e kostos së mallit.</p></div></div>
    <div className="form-grid two"><label className="field"><span>Valuta kryesore</span><select><option>EUR — Euro (€)</option></select></label><label className="field"><span>Norma standarde e TVSH-së</span><select><option>18%</option><option>8%</option><option>0%</option></select></label><label className="field"><span>Formati i numrave</span><select><option>1.234,56 €</option></select></label><label className="field"><span>Viti fiskal fillon</span><select><option>1 Janar</option></select></label></div>
    <div className="customs-section">
      <div className="customs-title"><span><Ship /></span><div><h3>Dogana & importi</h3><p>Përdoret për të llogaritur koston reale të produkteve të importuara para hyrjes në stok.</p></div></div>
      <div className="form-grid three"><label className="field"><span>Norma doganore standarde</span><div className="input-suffix"><input type="number" min="0" step="0.01" defaultValue="10" /><em>%</em></div></label><label className="field"><span>TVSH importi</span><div className="input-suffix"><input type="number" min="0" step="0.01" defaultValue="18" /><em>%</em></div></label><label className="field"><span>Tarifë fikse doganore</span><div className="input-suffix"><input type="number" min="0" step="0.01" defaultValue="25" /><em>€</em></div></label><label className="field"><span>Transporti mesatar</span><div className="input-suffix"><input type="number" min="0" step="0.01" defaultValue="350" /><em>€</em></div></label><label className="field"><span>Sigurimi i mallit</span><div className="input-suffix"><input type="number" min="0" step="0.01" defaultValue="0.5" /><em>%</em></div></label><label className="field"><span>Terminal / shpedicion</span><div className="input-suffix"><input type="number" min="0" step="0.01" defaultValue="80" /><em>€</em></div></label></div>
      <div className="customs-cards"><div><Percent /><span><strong>Dogana aplikohet mbi vlerën CIF</strong><small>Vlera e mallit + transport + sigurim.</small></span></div><div><FileCheck2 /><span><strong>Dokumentet e importit</strong><small>Numri i DUD-it, deklarata doganore dhe fatura e furnitorit.</small></span></div><div><Calculator /><span><strong>Kosto finale e stokut</strong><small>Dogana + TVSH importi + shpenzimet ndahen proporcionalisht në produkte.</small></span></div></div>
      <CustomsCostPreview />
    </div>
  </>;
}

function PaymentSettings() {
  return <><div className="settings-head"><div><h2>Mënyrat e pagesës</h2><p>Aktivizoni opsionet e pranueshme në shitje.</p></div></div><div className="payment-methods">{['Para të gatshme', 'Transfer bankar', 'Kartelë bankare', 'PayPal', 'Tjetër'].map((x, i) => <div key={x}><span><CreditCard /><strong>{x}</strong></span><Toggle label="" checked={i < 3} /></div>)}</div></>;
}

function NotificationSettings() {
  return <><div className="settings-head"><div><h2>Njoftimet</h2><p>Zgjidhni cilat ngjarje kërkojnë vëmendje.</p></div></div><div className="toggle-list"><Toggle label="Stok i ulët" checked /><Toggle label="Produkt pa stok" checked /><Toggle label="Faturë e papaguar" checked /><Toggle label="Afati i pagesës së furnitorit" checked /><Toggle label="Shitje e re" /><Toggle label="Transfer i stokut" checked /></div></>;
}

function SecuritySettings() {
  return <><div className="settings-head"><div><h2>Siguria</h2><p>Politikat e sesionit dhe autentikimit.</p></div></div><div className="security-card"><Lock /><div><strong>Autentikimi me dy faktorë</strong><p>Shtoni një shtresë mbrojtjeje për llogaritë administrative.</p></div><button type="button" className="btn btn-ghost">Konfiguro</button></div><div className="form-grid two"><label className="field"><span>Skadimi i sesionit</span><select><option>15 minuta</option><option>30 minuta</option><option>1 orë</option></select></label><label className="field"><span>Përpjekjet para bllokimit</span><select><option>5 përpjekje</option><option>3 përpjekje</option></select></label></div></>;
}

function BackupSettings() {
  return <><div className="settings-head"><div><h2>Rezervimi i të dhënave</h2><p>Planifikoni kopje të sigurta të databazës.</p></div></div><div className="backup-card"><DatabaseBackup /><div><strong>Rezervimi i fundit</strong><span>6 Korrik 2026, 02:00 · 248 MB</span></div><StatusPill /></div><button type="button" className="backup-action"><UploadCloud /><span><strong>Krijo rezervim tani</strong><small>Kopja ruhet në lokacionin e sigurt të konfiguruar.</small></span></button></>;
}

function WarehouseSettings() {
  return <><div className="settings-head"><div><h2>Konfigurimi i magazinave</h2><p>Rregullat globale të inventarit.</p></div></div><div className="toggle-list"><Toggle label="Lejo stok negativ vetëm për Super Admin" checked /><Toggle label="Rezervo stokun me konfirmimin e porosisë" checked /><Toggle label="Kërko audit fizik çdo muaj" checked /></div></>;
}

function CustomsCostPreview() {
  const goods = 10000;
  const transport = 350;
  const insurance = goods * 0.005;
  const cif = goods + transport + insurance;
  const customs = cif * 0.1 + 25;
  const importVat = (cif + customs) * 0.18;
  const total = cif + customs + importVat + 80;
  const eur = (value: number) => value.toLocaleString('de-DE', { style: 'currency', currency: 'EUR' });
  return <div className="customs-preview"><div><small>Shembull llogaritjeje</small><strong>Import prej 10.000 €</strong></div><p><span>Vlera CIF</span><b>{eur(cif)}</b></p><p><span>Dogana</span><b>{eur(customs)}</b></p><p><span>TVSH importi</span><b>{eur(importVat)}</b></p><p className="grand"><span>Kosto totale për stok</span><b>{eur(total)}</b></p></div>;
}

function Toggle({ label, checked = false }: { label: string; checked?: boolean }) {
  const [on, setOn] = useState(checked);
  return <button type="button" className={`toggle-row ${on ? 'on' : ''}`} onClick={() => setOn(!on)}>{label && <span>{label}</span>}<i><em /></i></button>;
}

function StatusPill() {
  return <span className="backup-ok"><Check /> I suksesshëm</span>;
}
