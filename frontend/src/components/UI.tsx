import { useEffect, useRef, type ReactNode } from 'react';
import { AlertCircle, ChevronLeft, ChevronRight, LoaderCircle, X } from 'lucide-react';

export function Modal({ title, children, onClose, footer, wide = false }: {
  title: string; children: ReactNode; onClose(): void; footer?: ReactNode; wide?: boolean;
}) {
  const ref = useRef<HTMLDivElement>(null);
  const closeRef = useRef(onClose);
  closeRef.current = onClose;
  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null;
    const priorOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    ref.current?.querySelector<HTMLElement>('input,select,textarea,button')?.focus();
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') closeRef.current();
      if (event.key === 'Tab') {
        const elements = [...(ref.current?.querySelectorAll<HTMLElement>('button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), a[href]') ?? [])];
        if (!elements.length) return;
        const first = elements[0], last = elements[elements.length - 1];
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
      }
    };
    document.addEventListener('keydown', onKey);
    return () => { document.body.style.overflow = priorOverflow; document.removeEventListener('keydown', onKey); previous?.focus(); };
  }, []);
  return <div className="modal-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}>
    <div ref={ref} className={`modal ${wide ? 'modal--wide' : ''}`} role="dialog" aria-modal="true" aria-label={title}>
      <div className="modal__head"><div><p className="eyebrow">WindGuard</p><h2>{title}</h2></div>
        <button className="icon-btn" type="button" onClick={onClose} aria-label="Uždaryti"><X size={20} /></button>
      </div>
      <div className="modal__body">{children}</div>
      {footer && <div className="modal__footer">{footer}</div>}
    </div>
  </div>;
}

export function ConfirmDialog({ subject, onCancel, onConfirm, busy }: {
  subject: string; onCancel(): void; onConfirm(): void; busy: boolean;
}) {
  return <Modal title="Patvirtinkite šalinimą" onClose={onCancel} footer={<>
    <button className="btn btn--ghost" onClick={onCancel} disabled={busy}>Atšaukti</button>
    <button className="btn btn--danger" onClick={onConfirm} disabled={busy}>{busy ? 'Šalinama...' : 'Ištrinti įrašą'}</button>
  </>}>
    <div className="confirm-icon"><AlertCircle size={25} /></div>
    <p>Ar tikrai norite ištrinti <strong>{subject}</strong>?</p>
    <p className="muted small">Jeigu įrašas turi susijusių duomenų, serveris neleis jo pašalinti.</p>
  </Modal>;
}

export function StatusChip({ value }: { value: string }) {
  const labels: Record<string, string> = {
    active: 'Aktyvus', planned: 'Planuojamas', inactive: 'Neaktyvus',
    operating: 'Veikianti', stopped: 'Sustabdyta', maintenance: 'Prižiūrima',
    low: 'Žemas', medium: 'Vidutinis', high: 'Aukštas', critical: 'Kritinis',
    new: 'Naujas', in_progress: 'Vykdomas', resolved: 'Išspręstas', closed: 'Uždarytas'
  };
  return <span className={`chip chip--${value}`}>{labels[value] || value}</span>;
}

export function Pagination({ page, totalPages, total, onPage }: {
  page: number; totalPages: number; total: number; onPage(n: number): void;
}) {
  return <div className="pagination">
    <span className="muted small">Įrašų: {total} · Puslapis {page} iš {Math.max(1, totalPages)}</span>
    <div className="pagination__actions">
      <button type="button" className="icon-btn outlined" aria-label="Ankstesnis puslapis"
        disabled={page <= 1} onClick={() => onPage(page - 1)}><ChevronLeft size={18} /></button>
      <button type="button" className="icon-btn outlined" aria-label="Kitas puslapis"
        disabled={page >= totalPages} onClick={() => onPage(page + 1)}><ChevronRight size={18} /></button>
    </div>
  </div>;
}

export function Loading({ label = 'Įkeliami duomenys...' }: { label?: string }) {
  return <div className="loading" role="status"><LoaderCircle className="spinner" size={25} /><span>{label}</span></div>;
}
export function Empty({ title, text }: { title: string; text: string }) {
  return <div className="empty"><div className="empty__icon"><AlertCircle size={24} /></div><h3>{title}</h3><p>{text}</p></div>;
}
export function ErrorPanel({ error, retry }: { error: string; retry?(): void }) {
  return <div className="error-panel" role="alert"><AlertCircle size={19} />
    <div><strong>Nepavyko įkelti duomenų</strong><p>{error}</p></div>
    {retry && <button className="btn btn--ghost" onClick={retry}>Bandyti dar kartą</button>}
  </div>;
}
export function Field({ title, children, note }: { title: string; children: ReactNode; note?: string }) {
  return <label className="field"><span>{title}</span>{children}{note && <small>{note}</small>}</label>;
}
export function PageHeader({ kicker, title, text, action }: { kicker: string; title: string; text?: string; action?: ReactNode }) {
  return <div className="page-heading"><div><p className="eyebrow">{kicker}</p><h1>{title}</h1>{text && <p className="muted">{text}</p>}</div>{action && <div className="page-heading__action">{action}</div>}</div>;
}
