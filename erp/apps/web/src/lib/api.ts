import axios from 'axios';

export const api = axios.create({ baseURL: import.meta.env.VITE_API_BASE_URL || '/api', withCredentials: true, timeout: 15_000 });

api.interceptors.request.use((config) => {
  const token = sessionStorage.getItem('blini_access');
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

let refreshing: Promise<string | null> | null = null;
api.interceptors.response.use((response) => response, async (error) => {
  const original = error.config;
  if (error.response?.status !== 401 || original?._retry || original?.url?.includes('/auth/')) throw error;
  original._retry = true;
  refreshing ??= api.post('/auth/refresh').then(({ data }) => {
    sessionStorage.setItem('blini_access', data.accessToken); return data.accessToken as string;
  }).catch(() => null).finally(() => { refreshing = null; });
  const token = await refreshing;
  if (!token) { sessionStorage.clear(); window.location.href = '/login'; throw error; }
  original.headers.Authorization = `Bearer ${token}`;
  return api(original);
});

export const errorMessage = (error: unknown) => axios.isAxiosError(error)
  ? error.response?.data?.error ?? error.response?.data?.title ?? error.message
  : error instanceof Error ? error.message : 'Ndodhi një gabim.';

export const money = (value: number | string | null | undefined) => new Intl.NumberFormat('sq-AL', { style: 'currency', currency: 'EUR' }).format(Number(value ?? 0));
export const number = (value: number | string | null | undefined) => new Intl.NumberFormat('sq-AL', { maximumFractionDigits: 3 }).format(Number(value ?? 0));
export const shortDate = (value: string | Date | null | undefined) => value ? new Intl.DateTimeFormat('sq-AL', { day: '2-digit', month: 'short', year: 'numeric' }).format(new Date(value)) : '—';
