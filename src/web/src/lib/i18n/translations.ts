import ka from './dicts/ka';
import en from './dicts/en';
import ru from './dicts/ru';
import type { Locale, TranslationDict } from './types';

export type { Locale, TranslationDict };

/**
 * All UI copy, keyed by locale. Per-locale dictionaries live under ./dicts/
 * (one file per language) — keep line counts comparable across files as a
 * coarse signal of translation coverage. Missing keys in <c>ru</c> fall through
 * to English via the resolver in ./language-context.tsx.
 */
export const translations: Record<Locale, TranslationDict> = { ka, en, ru };
