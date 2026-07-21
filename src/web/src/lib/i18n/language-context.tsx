'use client';

import { createContext, useContext, useState, useEffect, useCallback, type ReactNode } from 'react';
import { translations, type Locale } from './translations';
import { ApiError } from '../api';

/** Optional interpolation values; `{name}` placeholders in copy are replaced. */
export type TParams = Record<string, string | number>;

interface LanguageContextType {
  locale: Locale;
  t: (key: string, params?: TParams) => string;
  toggleLocale: () => void;
  setLocale: (locale: Locale) => void;
}

const LanguageContext = createContext<LanguageContextType | null>(null);

function lookup(locale: Locale, keys: string[]): string | undefined {
  let value: unknown = translations[locale];
  for (const k of keys) {
    value = (value as Record<string, unknown>)?.[k];
    if (value === undefined) return undefined;
  }
  return typeof value === 'string' ? value : undefined;
}

/** Replace `{name}` placeholders with values from `params` (leaves unknown ones intact). */
function interpolate(str: string, params?: TParams): string {
  if (!params) return str;
  return str.replace(/\{(\w+)\}/g, (match, name) =>
    Object.prototype.hasOwnProperty.call(params, name) ? String(params[name]) : match,
  );
}

function getTranslation(locale: Locale, key: string, params?: TParams): string {
  const keys = key.split('.');
  const primary = lookup(locale, keys);
  if (primary !== undefined) return interpolate(primary, params);
  if (locale === 'ru') {
    const fallback = lookup('en', keys);
    if (fallback !== undefined) return interpolate(fallback, params);
  }
  return key;
}

export function LanguageProvider({ children }: { children: ReactNode }) {
  const [locale, setLocaleState] = useState<Locale>('ka');
  const [mounted, setMounted] = useState(false);

  useEffect(() => {
    const saved = localStorage.getItem('locale') as Locale;
    const initial = (saved === 'ka' || saved === 'en' || saved === 'ru') ? saved : 'ka';
    setLocaleState(initial);
    document.body.classList.add(`lang-${initial}`);
    setMounted(true);
  }, []);

  const setLocale = useCallback((l: Locale) => {
    setLocaleState(l);
    localStorage.setItem('locale', l);
    document.documentElement.lang = l;
    document.body.classList.remove('lang-en', 'lang-ka', 'lang-ru');
    document.body.classList.add(`lang-${l}`);
  }, []);

  const toggleLocale = useCallback(() => {
    const next: Locale = locale === 'ka' ? 'en' : locale === 'en' ? 'ru' : 'ka';
    setLocale(next);
  }, [locale, setLocale]);

  const t = useCallback(
    (key: string, params?: TParams): string => getTranslation(locale, key, params),
    [locale],
  );

  // Prevent hydration mismatch - render with default locale until mounted
  if (!mounted) {
    const defaultT = (key: string, params?: TParams): string => getTranslation('ka', key, params);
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

/**
 * Resolve a caught error to a user-safe, localized string.
 *
 * Behavior:
 *   - <c>ApiError</c> with <c>isCanned = true</c>  → translate via
 *     <c>errors.*</c> keys (the canned status-class fallbacks from
 *     <c>userFacingMessage</c>).
 *   - <c>ApiError</c> with <c>isCanned = false</c> → return <c>err.message</c>
 *     as-is; the server picked deliberately specific copy ("Email already
 *     in use", "Cannot send messages to admin..."). Specificity beats
 *     localization here because those messages are themselves curated and
 *     would lose meaning if collapsed to a generic "Bad request" key.
 *   - Anything else → <c>errors.generic</c>.
 *
 * Components consume this AFTER apiFetch throws — the helper has to be
 * a hook so it can read locale; that's why it isn't inside api.ts.
 */
/** Map well-known backend error messages to i18n keys so non-canned
 *  errors are still localized when the user's language isn't English. */
const KNOWN_MESSAGES: Record<string, string> = {
  'That phone number is already registered.': 'errors.phoneTaken',
  'That phone number is already in use.':     'errors.phoneTaken',
  'That email is already in use.':            'errors.emailTaken',
  'Incorrect password.':                      'errors.incorrectPassword',
};

export function useErrorMessage() {
  const { t } = useLanguage();
  return useCallback((err: unknown): string => {
    if (err instanceof ApiError) {
      if (!err.isCanned) {
        const key = KNOWN_MESSAGES[err.message];
        return key ? t(key) : err.message;
      }
      switch (err.status) {
        case 400:
        case 422: return t('errors.badRequest');
        case 401: return t('errors.unauthenticated');
        case 403: return t('errors.forbidden');
        case 404: return t('errors.notFound');
        case 409: return t('errors.conflict');
        case 413: return t('errors.payloadTooLarge');
        case 415: return t('errors.unsupportedMedia');
        case 429: return t('errors.rateLimited');
        default:
          if (err.status >= 500) return t('errors.serverError');
          return t('errors.generic');
      }
    }
    return t('errors.generic');
  }, [t]);
}
