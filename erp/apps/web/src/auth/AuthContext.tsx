import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { api } from '../lib/api';

export type SessionUser = { id: string; email: string; firstName: string; lastName: string; role: string; avatarUrl?: string };
type AuthValue = { user: SessionUser | null; loading: boolean; demoMode: boolean; login: (email: string, password: string) => Promise<void>; logout: () => Promise<void> };
const AuthContext = createContext<AuthValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<SessionUser | null>(() => {
    const saved = sessionStorage.getItem('blini_user');
    if (!sessionStorage.getItem('blini_access')) return null;
    return saved ? JSON.parse(saved) : null;
  });
  const [loading, setLoading] = useState(true);
  const demoMode = false;

  useEffect(() => {
    if (!sessionStorage.getItem('blini_access') || demoMode) { setLoading(false); return; }
    api.get('/auth/me').then(({ data }) => { setUser(data.user); sessionStorage.setItem('blini_user', JSON.stringify(data.user)); })
      .catch(() => { sessionStorage.clear(); setUser(null); }).finally(() => setLoading(false));
  }, [demoMode]);

  const login = async (email: string, password: string) => {
    const { data } = await api.post('/auth/login', { email, password });
    sessionStorage.setItem('blini_access', data.accessToken);
    sessionStorage.setItem('blini_user', JSON.stringify(data.user));
    setUser(data.user);
  };
  const logout = async () => { if (!demoMode) await api.post('/auth/logout').catch(() => undefined); sessionStorage.clear(); setUser(null); };
  const value = useMemo(() => ({ user, loading, login, logout, demoMode }), [user, loading, demoMode]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export const useAuth = () => { const value = useContext(AuthContext); if (!value) throw new Error('AuthProvider missing'); return value; };
