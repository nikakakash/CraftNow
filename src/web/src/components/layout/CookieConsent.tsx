'use client';

import { useEffect, useState } from 'react';
import Link from 'next/link';
import { useLanguage } from '@/lib/i18n';
import { X } from 'lucide-react';

const STORAGE_KEY = 'craftnow-cookie-consent';

/**
 * Lightweight cookie consent banner. CraftNow uses only essential cookies
 * (auth tokens in localStorage, not cookies), so this is primarily a
 * legal/trust signal rather than a functional gate. Persists the user's
 * choice in localStorage; once dismissed, never shows again.
 */
export function CookieConsent() {
  const { t } = useLanguage();
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    // Show only if user hasn't already made a choice
    const stored = localStorage.getItem(STORAGE_KEY);
    if (!stored) {
      // Small delay so it doesn't flash on first paint
      const timer = setTimeout(() => setVisible(true), 1000);
      return () => clearTimeout(timer);
    }
  }, []);

  const accept = () => {
    localStorage.setItem(STORAGE_KEY, 'accepted');
    setVisible(false);
  };

  const decline = () => {
    localStorage.setItem(STORAGE_KEY, 'declined');
    setVisible(false);
  };

  if (!visible) return null;

  return (
    <div
      className="fixed bottom-0 left-0 right-0 z-50 p-4 sm:p-6"
      style={{ pointerEvents: 'none' }}
    >
      <div
        className="max-w-lg mx-auto sm:mx-0 sm:ml-6 rounded-[14px] p-5 sm:p-6"
        style={{
          background: 'var(--paper)',
          border: '1px solid var(--line-soft)',
          boxShadow: '0 -4px 24px rgba(0,0,0,0.08)',
          pointerEvents: 'auto',
        }}
      >
        {/* Close button */}
        <button
          onClick={decline}
          className="absolute top-3 right-3 rounded-full p-1 transition-opacity hover:opacity-60"
          style={{ color: 'var(--muted)' }}
          aria-label="Close"
        >
          <X className="w-4 h-4" />
        </button>

        <p
          className="text-sm pr-6"
          style={{ color: 'var(--ink)', lineHeight: 1.55 }}
        >
          {t('cookie.message')}{' '}
          <Link
            href="/privacy"
            className="underline transition-opacity hover:opacity-70"
            style={{ color: 'var(--accent)' }}
          >
            {t('cookie.learnMore')}
          </Link>
        </p>

        <div className="flex items-center gap-3 mt-4">
          <button
            onClick={accept}
            className="px-4 py-2 rounded-lg text-sm font-medium transition-colors"
            style={{
              background: 'var(--ink)',
              color: 'var(--paper)',
              border: 'none',
              cursor: 'pointer',
            }}
          >
            {t('cookie.accept')}
          </button>
          <button
            onClick={decline}
            className="px-4 py-2 rounded-lg text-sm font-medium transition-colors"
            style={{
              background: 'transparent',
              color: 'var(--ink)',
              border: '1px solid var(--line-soft)',
              cursor: 'pointer',
            }}
          >
            {t('cookie.decline')}
          </button>
        </div>
      </div>
    </div>
  );
}
