import { createContext, useCallback, useContext, useState, type ReactNode } from 'react';
import { CheckCircle2, X, AlertTriangle } from 'lucide-react';

type Toast = { id: number; text: string; tone: 'success' | 'error' };
const Context = createContext<((text: string, tone?: Toast['tone']) => void) | null>(null);
let nextId = 0;

export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<Toast[]>([]);
  const notify = useCallback((text: string, tone: Toast['tone'] = 'success') => {
    const id = ++nextId;
    setToasts(list => [...list, { id, text, tone }].slice(-4));
    setTimeout(() => setToasts(list => list.filter(item => item.id !== id)), 4500);
  }, []);
  return <Context.Provider value={notify}>
    {children}
    <div className="toast-stack" role="region" aria-label="Pranešimai">
      {toasts.map(item => <div key={item.id} className={`toast toast--${item.tone}`} role="status">
        {item.tone === 'success' ? <CheckCircle2 size={19} /> : <AlertTriangle size={19} />}
        <span>{item.text}</span>
        <button type="button" className="icon-btn" aria-label="Uždaryti pranešimą" onClick={() => setToasts(list => list.filter(t => t.id !== item.id))}><X size={16} /></button>
      </div>)}
    </div>
  </Context.Provider>;
}

export function useToast() {
  const context = useContext(Context);
  if (!context) throw new Error('useToast turi būti po ToastProvider');
  return context;
}
