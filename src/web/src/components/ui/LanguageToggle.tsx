'use client';

import { useLanguage } from '@/lib/i18n/language-context';

export function LanguageToggle() {
  const { locale, toggleLocale } = useLanguage();

  return (
    <button
      onClick={toggleLocale}
      className="px-2.5 py-1 rounded-lg text-xs font-bold border transition-all duration-300
        bg-navy-800 border-white/10 text-slate-300 hover:border-amber-500/50 hover:text-amber-400"
      title={locale === 'ka' ? 'Switch to English' : '\u10E5\u10D0\u10E0\u10D7\u10E3\u10DA\u10D6\u10D4 \u10D2\u10D0\u10D3\u10D0\u10E0\u10D7\u10D5\u10D0'}
    >
      {locale === 'ka' ? 'EN' : '\u10E5\u10D0'}
    </button>
  );
}
