'use client';

import { createContext, useContext, useState, useEffect, useCallback, type ReactNode } from 'react';
import { translations, type Locale } from './translations';

interface LanguageContextType {
  locale: Locale;
  t: (key: string) => string;
  toggleLocale: () => void;
  setLocale: (locale: Locale) => void;
}

const LanguageContext = createContext<LanguageContextType | null>(null);

function getTranslation(locale: Locale, key: string): string {
  const keys = key.split('.');
  let value: unknown = translations[locale];
  for (const k of keys) {
    value = (value as Record<string, unknown>)?.[k];
    if (value === undefined) return key;
  }
  return typeof value === 'string' ? value : key;
}

export function LanguageProvider({ children }: { children: ReactNode }) {
  const [locale, setLocaleState] = useState<Locale>('ka');
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    const saved = localStorage.getItem('locale') as Locale;
    const initial = (saved === 'ka' || saved === 'en') ? saved : 'ka';
    setLocaleState(initial);
    document.body.classList.add(`lang-${initial}`);
    setMounted(true);
  }, []);

  const setLocale = useCallback((l: Locale) => {
    setLocaleState(l);
    localStorage.setItem('locale', l);
    document.documentElement.lang = l;
    document.body.classList.remove('lang-en', 'lang-ka');
    document.body.classList.add(`lang-${l}`);
  }, []);

  const toggleLocale = useCallback(() => {
    setLocale(locale === 'ka' ? 'en' : 'ka');
  }, [locale, setLocale]);

  const t = useCallback(
    (key: string): string => getTranslation(locale, key),
    [locale],
  );

  // Prevent hydration mismatch - render with default locale until mounted
  if (!mounted) {
    const defaultT = (key: string): string => getTranslation('ka', key);
    return (
      <LanguageContext.Provider
        value={{ locale: 'ka', t: defaultT, toggleLocale: () => {}, setLocale: () => {} }}
      >
        {children}
      </LanguageContext.Provider>
    );
  }

  return (
    <LanguageContext.Provider value={{ locale, t, toggleLocale, setLocale }}>
      {children}
    </LanguageContext.Provider>
  );
}

export function useLanguage() {
  const ctx = useContext(LanguageContext);
  if (!ctx) throw new Error('useLanguage must be used within LanguageProvider');
  return ctx;
}
