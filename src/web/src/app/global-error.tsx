'use client';

import { useEffect } from 'react';

/**
 * Last-resort error boundary. Next.js renders this when an error is thrown
 * in the root layout itself — at that point the providers (Auth, Chat, Theme,
 * Language) haven't mounted yet, so we can't use any of them. The component
 * must render its own &lt;html&gt;/&lt;body&gt; per the App Router contract.
 *
 * For everything below the root layout, see app/error.tsx — that one keeps
 * the editorial chrome and translates copy via useLanguage().
 *
 * Copy is intentionally English-only here. By the time we're rendering this,
 * the i18n dict almost certainly failed to load — adding a fallback locale
 * resolver would just be more code that could break before being needed.
 */
export default function GlobalError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  useEffect(() => {
    console.warn('[global-error.tsx] caught:', error);
  }, [error]);

  return (
    <html lang="en">
      <body
        style={{
          margin: 0,
          minHeight: '100vh',
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          padding: '24px',
          fontFamily: 'system-ui, -apple-system, sans-serif',
          background: '#FFFDF7',
          color: '#1c1917',
        }}
      >
        <div
          style={{
            maxWidth: 480,
            width: '100%',
            textAlign: 'center',
            padding: '40px',
            border: '1px solid #e8e2d6',
            borderRadius: 14,
            background: '#FAF6EE',
          }}
        >
          <p
            style={{
              fontFamily: 'ui-monospace, SFMono-Regular, monospace',
              fontSize: 11,
              letterSpacing: '0.12em',
              opacity: 0.55,
              textTransform: 'uppercase',
              margin: '0 0 16px',
            }}
          >
            FATAL
          </p>
          <h1
            style={{
              fontFamily: 'Georgia, "Times New Roman", serif',
              fontSize: 'clamp(28px, 5vw, 40px)',
              lineHeight: 1.1,
              letterSpacing: '-0.02em',
              fontWeight: 400,
              margin: '0 0 16px',
            }}
          >
            Something went wrong
          </h1>
          <p style={{ fontSize: 14, color: '#78716c', margin: '0 0 32px' }}>
            The application hit an unrecoverable error. Reloading usually helps.
          </p>

          {process.env.NODE_ENV !== 'production' && error.digest && (
            <p
              style={{
                fontFamily: 'ui-monospace, SFMono-Regular, monospace',
                fontSize: 12,
                color: '#78716c',
                opacity: 0.7,
                margin: '0 0 24px',
              }}
            >
              Error reference: {error.digest}
            </p>
          )}

          <button
            type="button"
            onClick={reset}
            style={{
              padding: '10px 24px',
              fontSize: 14,
              fontWeight: 500,
              background: '#1c1917',
              color: '#fff',
              border: 'none',
              borderRadius: 999,
              cursor: 'pointer',
            }}
          >
            Reload
          </button>
        </div>
      </body>
    </html>
  );
}
