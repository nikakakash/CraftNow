'use client';

import { useEffect, useRef, useState } from 'react';
import { useLanguage } from '@/lib/i18n/language-context';
import type { Locale } from '@/lib/i18n/translations';
import { Check, ChevronDown } from 'lucide-react';

const OPTIONS: { code: Locale; short: string; name: string }[] = [
  { code: 'ka', short: 'ქა', name: 'ქართული' },
  { code: 'en', short: 'EN', name: 'English' },
  { code: 'ru', short: 'RU', name: 'Русский' },
];

export function LanguageToggle() {
  const { locale, setLocale } = useLanguage();
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);

  // Close on outside click or Escape.
  useEffect(() => {
    if (!open) return;
    const onClick = (e: MouseEvent) => {
      if (ref.current && !ref.current.contains(e.target as Node)) setOpen(false);
    };
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') setOpen(false); };
    document.addEventListener('mousedown', onClick);
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('mousedown', onClick);
      document.removeEventListener('keydown', onKey);
    };
  }, [open]);

  const current = OPTIONS.find(o => o.code === locale) ?? OPTIONS[0];

  return (
    <div ref={ref} className="relative">
      <button
        type="button"
        onClick={() => setOpen(v => !v)}
        aria-haspopup="listbox"
        aria-expanded={open}
        className="flex items-center gap-1 px-2.5 py-1 rounded-lg text-xs font-bold border transition-colors
          bg-white/10 border-white/20 text-stone-300 hover:bg-white/20 hover:text-white"
      >
        {current.short}
        <ChevronDown size={12} className={`transition-transform ${open ? 'rotate-180' : ''}`} />
      </button>

      {open && (
        <ul
          role="listbox"
          className="absolute right-0 mt-1 min-w-[140px] rounded-lg border border-stone-200 bg-white
            shadow-lg overflow-hidden z-50
            dark:border-stone-700 dark:bg-stone-900"
        >
          {OPTIONS.map(opt => {
            const active = opt.code === locale;
            return (
              <li key={opt.code}>
                <button
                  type="button"
                  role="option"
                  aria-selected={active}
                  onClick={() => { setLocale(opt.code); setOpen(false); }}
                  className={`w-full flex items-center justify-between px-3 py-2 text-sm transition-colors
                    ${active
                      ? 'bg-amber-50 text-amber-700 dark:bg-stone-800 dark:text-amber-400'
                      : 'text-stone-700 hover:bg-stone-50 dark:text-stone-200 dark:hover:bg-stone-800'}`}
                >
                  <span>{opt.name}</span>
                  {active && <Check size={14} />}
                </button>
              </li>
            );
          })}
        </ul>
      )}
    </div>
  );
}
