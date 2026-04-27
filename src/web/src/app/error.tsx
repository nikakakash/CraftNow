'use client';

import { useEffect } from 'react';
import Link from 'next/link';
import { useLanguage } from '@/lib/i18n';

/**
 * Per-route error boundary. Next.js App Router catches any uncaught error
 * thrown during rendering, in event handlers, or in effects below this
 * segment and renders this component instead of a blank page.
 *
 * The `error.digest` field is populated by Next.js for server-rendered
 * errors — it's a hash you can grep for in server logs. Shown in dev only
 * so non-technical users don't see a hex string.
 *
 * Note: this only catches errors below the root layout. If the layout
 * itself throws, <see cref="GlobalError"/> in app/global-error.tsx takes over.
 */
export default function RouteError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  const { t } = useLanguage();

  useEffect(() => {
    // Surface the error in dev tools. In prod, this is where a real
    // observability layer (Sentry/LogRocket) would hook in.
    console.warn('[error.tsx] caught:', error);
  }, [error]);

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
          className="font-mono uppercase mb-4"
          style={{ fontSize: 11, letterSpacing: '0.12em', opacity: 0.55 }}
        >
          ERROR
        </p>
        <h1
          className="serif font-normal mb-4"
          style={{ fontSize: 'clamp(28px, 5vw, 40px)', lineHeight: 1.1, letterSpacing: '-0.02em' }}
        >
          {t('errorPage.title')}
        </h1>
        <p className="text-sm mb-8" style={{ color: 'var(--muted)' }}>
          {t('errorPage.message')}
        </p>

        {process.env.NODE_ENV !== 'production' && error.digest && (
          <p
            className="font-mono text-xs mb-6"
            style={{ color: 'var(--muted)', opacity: 0.6 }}
          >
            {t('errorPage.digestLabel')}: {error.digest}
          </p>
        )}

        <div className="flex gap-3 justify-center">
          <button
            type="button"
            onClick={reset}
            className="btn btn-primary"
            style={{ padding: '10px 20px', fontSize: 14 }}
          >
            {t('errorPage.tryAgain')}
          </button>
          <Link
            href="/"
            className="btn btn-secondary"
            style={{ padding: '10px 20px', fontSize: 14 }}
          >
            {t('errorPage.goHome')}
          </Link>
        </div>
      </div>
    </div>
  );
}
