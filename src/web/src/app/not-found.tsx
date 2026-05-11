'use client';

import Link from 'next/link';
import { useLanguage } from '@/lib/i18n';

export default function NotFound() {
  const { t } = useLanguage();

  return (
    <div
      className="min-h-screen flex items-center justify-center px-4 py-16"
      style={{ background: 'var(--paper)' }}
    >
      <div
        className="max-w-md w-full text-center p-10 rounded-[14px]"
        style={{ border: '1px solid var(--line-soft)', background: 'var(--paper-warm)' }}
      >
        <p
          className="font-mono uppercase mb-2"
          style={{ fontSize: 11, letterSpacing: '0.12em', opacity: 0.55 }}
        >
          404
        </p>
        <h1
          className="serif font-normal mb-4"
          style={{ fontSize: 'clamp(28px, 5vw, 40px)', lineHeight: 1.1, letterSpacing: '-0.02em' }}
        >
          {t('notFound.title')}
        </h1>
        <p className="text-sm mb-8" style={{ color: 'var(--muted)' }}>
          {t('notFound.message')}
        </p>

        <Link
          href="/"
          className="btn btn-primary inline-block"
          style={{ padding: '10px 24px', fontSize: 14 }}
        >
          {t('notFound.goHome')}
        </Link>
      </div>
    </div>
  );
}
