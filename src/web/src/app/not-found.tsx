'use client';

import Link from 'next/link';
import { useLanguage } from '@/lib/i18n';

export default function NotFound() {
  const { t } = useLanguage();

  return (
    <div className="min-h-screen page-glow flex items-center justify-center px-4">
      <div className="glass p-12 rounded-2xl text-center max-w-md w-full">
        <h1 className="text-8xl font-extrabold gradient-text mb-4">{t('notFound.title')}</h1>
        <p className="text-xl text-slate-400 mb-8">
          {t('notFound.message')}
        </p>
        <Link
          href="/"
          className="inline-flex items-center justify-center gap-2 px-7 py-3.5 text-base font-bold rounded-xl bg-gradient-to-r from-amber-500 to-amber-600 text-navy-900 hover:shadow-lg hover:shadow-amber-500/25 hover:scale-[1.02] transition-all duration-300"
        >
          {t('notFound.goHome')}
        </Link>
      </div>
    </div>
  );
}
