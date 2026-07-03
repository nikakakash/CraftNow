'use client';

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { X } from 'lucide-react';

type ToastVariant = 'info' | 'success' | 'error';

interface ToastItem {
  id: number;
  title?: string;
  body: string;
  variant: ToastVariant;
}

interface ShowToastOptions {
  body: string;
  title?: string;
  variant?: ToastVariant;
  /** ms before auto-dismiss; 0 keeps it until dismissed. Default 6000. */
  duration?: number;
}

interface ToastContextValue {
  showToast: (opts: ShowToastOptions) => void;
}

const ToastContext = createContext<ToastContextValue | null>(null);

let counter = 0;

/**
 * Minimal app-wide toast provider. Lives in the root layout so toasts survive
 * client-side navigation (e.g. a signup toast that persists onto the landing
 * page). Copy is passed in already-localized by the caller via `t('key')`.
 */
export function ToastProvider({ children }: { children: ReactNode }) {
  const [toasts, setToasts] = useState<ToastItem[]>([]);

  const dismiss = useCallback((id: number) => {
    setToasts((prev) => prev.filter((x) => x.id !== id));
  }, []);

  const showToast = useCallback((opts: ShowToastOptions) => {
    const id = ++counter;
    setToasts((prev) => [
      ...prev,
      { id, title: opts.title, body: opts.body, variant: opts.variant ?? 'info' },
    ]);
    const duration = opts.duration ?? 6000;
    if (duration > 0) window.setTimeout(() => dismiss(id), duration);
  }, [dismiss]);

  return (
    <ToastContext.Provider value={{ showToast }}>
      {children}
      <div
        className="fixed z-[70] flex flex-col gap-2 left-4 right-4 top-4 sm:left-auto sm:right-6 sm:top-6 sm:w-[380px] pointer-events-none"
        aria-live="polite"
        role="status"
      >
        {toasts.map((toast) => (
          <ToastCard key={toast.id} toast={toast} onDismiss={() => dismiss(toast.id)} />
        ))}
      </div>
    </ToastContext.Provider>
  );
}

function ToastCard({ toast, onDismiss }: { toast: ToastItem; onDismiss: () => void }) {
  // Enter animation via a mount flag (avoids a globals.css keyframe dependency).
  const [shown, setShown] = useState(false);
  const raf = useRef<number | null>(null);
  useEffect(() => {
    raf.current = requestAnimationFrame(() => setShown(true));
    return () => { if (raf.current) cancelAnimationFrame(raf.current); };
  }, []);

  const accent =
    toast.variant === 'error' ? '#E53E3E' : toast.variant === 'success' ? '#2FB673' : 'var(--accent)';

  return (
    <div
      className="pointer-events-auto rounded-[14px] p-4 pr-10 relative transition-all duration-300"
      style={{
        background: 'var(--paper)',
        border: '1px solid var(--line-soft)',
        borderLeft: `3px solid ${accent}`,
        boxShadow: '0 12px 28px -16px rgba(14, 14, 14, 0.25)',
        opacity: shown ? 1 : 0,
        transform: shown ? 'translateY(0)' : 'translateY(-8px)',
      }}
    >
      {toast.title && (
        <div className="text-[14px] font-semibold mb-0.5" style={{ color: 'var(--ink)' }}>
          {toast.title}
        </div>
      )}
      <div className="text-[13px] leading-[1.5]" style={{ color: 'var(--ink)', opacity: 0.75 }}>
        {toast.body}
      </div>
      <button
        type="button"
        onClick={onDismiss}
        aria-label="Dismiss"
        className="absolute top-3 right-3 opacity-50 hover:opacity-100 transition-opacity"
        style={{ color: 'var(--ink)' }}
      >
        <X className="w-4 h-4" />
      </button>
    </div>
  );
}

export function useToast() {
  const ctx = useContext(ToastContext);
  if (!ctx) throw new Error('useToast must be used within ToastProvider');
  return ctx;
}
