import { ChevronLeft, ChevronRight, Search, X } from 'lucide-react';
import type { ReactNode } from 'react';

export function PageHeader({ eyebrow, title, description, actions }: { eyebrow?: string; title: string; description?: string; actions?: ReactNode }) {
  return <div className="page-header"><div>{eyebrow && <div className="eyebrow">{eyebrow}</div>}<h1>{title}</h1>{description && <p>{description}</p>}</div>{actions && <div className="header-actions">{actions}</div>}</div>;
}

export function StatusBadge({ value }: { value: string | number | null | undefined }) {
  const text = String(value ?? '—');
  const key = text.toLowerCase().replace(/[_ ]/g, '-');
  return <span className={`status status-${key}`}>{text.replace(/([a-z])([A-Z])/g, '$1 $2')}</span>;
}

export type Column<T> = { key: string; label: string; render?: (item: T) => ReactNode; align?: 'left' | 'right' | 'center'; hideMobile?: boolean };
export function DataTable<T extends { id?: string | number }>({ columns, rows, loading, empty = 'Nuk u gjetën të dhëna.', page = 1, pages = 1, onPage }: { columns: Column<T>[]; rows: T[]; loading?: boolean; empty?: string; page?: number; pages?: number; onPage?: (page: number) => void }) {
  return <div className="table-wrap"><table><thead><tr>{columns.map(c => <th key={c.key} className={`${c.align ? `align-${c.align}` : ''} ${c.hideMobile ? 'hide-mobile' : ''}`}>{c.label}</th>)}</tr></thead>
    <tbody>{loading ? Array.from({ length: 6 }).map((_, i) => <tr key={i}>{columns.map(c => <td key={c.key}><span className="skeleton" /></td>)}</tr>) : rows.length ? rows.map((row, i) => <tr key={row.id ?? i}>{columns.map(c => <td key={c.key} className={`${c.align ? `align-${c.align}` : ''} ${c.hideMobile ? 'hide-mobile' : ''}`}>{c.render ? c.render(row) : String((row as Record<string, unknown>)[c.key] ?? '—')}</td>)}</tr>) : <tr><td colSpan={columns.length}><div className="empty-state"><Search size={28} /><strong>{empty}</strong><span>Ndryshoni filtrat ose shtoni një rekord të ri.</span></div></td></tr>}</tbody></table>
    {pages > 1 && <div className="pagination"><span>Faqja {page} nga {pages}</span><div><button className="icon-btn" disabled={page <= 1} onClick={() => onPage?.(page - 1)}><ChevronLeft size={17} /></button><button className="icon-btn" disabled={page >= pages} onClick={() => onPage?.(page + 1)}><ChevronRight size={17} /></button></div></div>}</div>;
}

export function Modal({ open, title, description, children, onClose, wide }: { open: boolean; title: string; description?: string; children: ReactNode; onClose: () => void; wide?: boolean }) {
  if (!open) return null;
  return <div className="modal-backdrop" onMouseDown={onClose}><div className={`modal ${wide ? 'modal-wide' : ''}`} onMouseDown={e => e.stopPropagation()} role="dialog" aria-modal="true"><div className="modal-head"><div><h2>{title}</h2>{description && <p>{description}</p>}</div><button className="icon-btn" onClick={onClose} aria-label="Mbyll"><X size={19} /></button></div>{children}</div></div>;
}

export function ConfirmDialog({ open, title = 'A jeni të sigurt?', message, confirmText = 'Po, vazhdo', danger = true, busy, onConfirm, onClose }: { open: boolean; title?: string; message: string; confirmText?: string; danger?: boolean; busy?: boolean; onConfirm: () => void; onClose: () => void }) {
  return <Modal open={open} title={title} onClose={onClose}><p className="confirm-copy">{message}</p><div className="modal-actions"><button className="btn btn-ghost" onClick={onClose}>Anulo</button><button className={`btn ${danger ? 'btn-danger' : 'btn-primary'}`} disabled={busy} onClick={onConfirm}>{busy ? 'Duke punuar…' : confirmText}</button></div></Modal>;
}

export function SearchBox({ value, onChange, placeholder = 'Kërko…' }: { value: string; onChange: (value: string) => void; placeholder?: string }) {
  return <label className="search-box"><Search size={17} /><input value={value} onChange={e => onChange(e.target.value)} placeholder={placeholder} /><kbd>⌘ K</kbd></label>;
}
