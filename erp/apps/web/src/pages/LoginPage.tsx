import { useState, type FormEvent } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { ArrowRight, CheckCircle2, Eye, EyeOff, LockKeyhole, Mail, ShieldCheck } from 'lucide-react';
import { toast } from 'sonner';
import { useAuth } from '../auth/AuthContext';
import { errorMessage } from '../lib/api';

export default function LoginPage() {
  const { user, login } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [show, setShow] = useState(false);
  const [busy, setBusy] = useState(false);

  if (user) return <Navigate to="/dashboard" replace />;

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    setBusy(true);
    try {
      await login(email, password);
      toast.success('Mirë se erdhët në Blini ERP');
      navigate('/dashboard');
    } catch (error) {
      toast.error(errorMessage(error));
    } finally {
      setBusy(false);
    }
  };

  return <div className="login-page">
    <section className="login-visual">
      <div className="login-pattern" />
      <div className="visual-content">
        <div className="visual-brand"><div className="brand-symbol large"><span>B</span><span>G</span></div><div><strong>BLINI GROUP</strong><small>DEMO</small></div></div>
        <div className="visual-message">
          <span className="secure-label"><ShieldCheck size={17} /> DEMO · ERP</span>
          <h1>Kontroll i plotë.<br />Rritje pa kufij.</h1>
          <p>Një platformë e vetme për inventarin, shitjet, magazinat dhe financat e Blini Group.</p>
          <div className="visual-points"><span><CheckCircle2 /> Stok në kohë reale</span><span><CheckCircle2 /> Raporte të avancuara</span><span><CheckCircle2 /> Siguri sipas roleve</span></div>
        </div>
        <div className="visual-contact"><span>BLINI GROUP DEMO</span><span>demo@example.com</span></div>
      </div>
    </section>
    <section className="login-form-side">
      <div className="mobile-brand"><div className="brand-symbol"><span>B</span><span>G</span></div><strong>BLINI GROUP</strong></div>
      <form className="login-card" onSubmit={submit}>
        <div className="login-heading"><span>Mirë se u kthyet</span><h2>Hyni në llogarinë tuaj</h2><p>Përdorni kredencialet tuaja për të vazhduar.</p></div>
        <label className="field"><span>Adresa e emailit</span><div className="input-icon"><Mail size={18} /><input type="email" required autoComplete="username" value={email} onChange={e => setEmail(e.target.value)} placeholder="demo@example.com" /></div></label>
        <label className="field"><span>Fjalëkalimi</span><div className="input-icon"><LockKeyhole size={18} /><input type={show ? 'text' : 'password'} required minLength={8} autoComplete="current-password" value={password} onChange={e => setPassword(e.target.value)} /><button type="button" aria-label={show ? 'Fshih fjalëkalimin' : 'Shfaq fjalëkalimin'} onClick={() => setShow(!show)}>{show ? <EyeOff size={18} /> : <Eye size={18} />}</button></div></label>
        <button className="login-submit" disabled={busy}>{busy ? <span className="spinner" /> : <>Hyr në sistem <ArrowRight size={19} /></>}</button>
        <div className="login-security"><ShieldCheck size={17} /><span>Demonstrim lokal me të dhëna shembull</span></div>
      </form>
      <div className="login-foot">© 2026 Blini Group Demo · Të gjitha të drejtat e rezervuara</div>
    </section>
  </div>;
}
