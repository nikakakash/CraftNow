'use client';

import { useEffect, useState } from 'react';
import { useAuth } from '@/lib/auth-context';
import { api } from '@/lib/api';
import { usePresence } from '@/lib/presence-context';
import { useLanguage } from '@/lib/i18n';
import { UserRole } from '@/lib/types';
import {
  getCachedPresenceMode,
  setCachedPresenceMode,
} from '@/lib/craftsman-presence-cache';

/**
 * Nav-level "Go online" toggle. Only rendered when the authenticated user is
 * a craftsman whose <c>MapPresenceMode</c> is <c>Live</c>. Reads localStorage
 * first so the navbar renders instantly on every navigation; falls back to a
 * profile fetch on cache miss / stale (>1h) and populates the cache.
 * <see cref="ServiceLocationSection"/> write-updates this cache on mode save,
 * so the navbar reflects settings changes without waiting for TTL.
 */
export function PresenceToggle({ className }: { className?: string } = {}) {
  const { user } = useAuth();
  const { isOnline, onlineUntil, error, goOnline, goOffline } = usePresence();
  const { t } = useLanguage();
  const [isLiveMode, setIsLiveMode] = useState(false);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!user || user.role !== UserRole.Craftsman) {
      setIsLiveMode(false);
      return;
    }

    // Fast path: cached value is fresh, skip the fetch entirely.
    const cached = getCachedPresenceMode(user.userId);
    if (cached !== null) {
      setIsLiveMode(cached === 'Live');
      return;
    }

    // Slow path: cache miss or stale — fetch and repopulate.
    let cancelled = false;
    api.craftsmen.get(user.userId)
      .then((profile) => {
        if (cancelled) return;
        const mode = profile.mapPresenceMode ?? 'Off';
        setIsLiveMode(mode === 'Live');
        setCachedPresenceMode(user.userId, mode);
      })
      .catch(() => {
        if (!cancelled) setIsLiveMode(false);
      });
    return () => { cancelled = true; };
  }, [user]);

  if (!user || user.role !== UserRole.Craftsman || !isLiveMode) return null;

  const handleClick = async () => {
    if (busy) return;
    setBusy(true);
    try {
      if (isOnline) await goOffline();
      else await goOnline();
    } finally {
      setBusy(false);
    }
  };

  const untilText = onlineUntil
    ? onlineUntil.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })
    : '';

  return (
    <button
      type="button"
      onClick={handleClick}
      disabled={busy}
      title={error ?? undefined}
      className={`${className ?? 'hidden md:inline-flex'} items-center gap-2 px-2.5 py-1 rounded-lg text-xs font-medium border transition-colors ${
        isOnline
          ? 'bg-emerald-50 dark:bg-emerald-500/10 text-emerald-700 dark:text-emerald-400 border-emerald-500/30 hover:bg-emerald-100 dark:hover:bg-emerald-500/20'
          : 'bg-stone-50 dark:bg-stone-800 text-stone-500 dark:text-stone-400 border-stone-300 dark:border-stone-700 hover:bg-stone-100 dark:hover:bg-stone-700'
      } disabled:opacity-60 disabled:cursor-wait`}
    >
      <span
        className={`inline-block w-2 h-2 rounded-full ${
          isOnline ? 'bg-emerald-500 animate-pulse' : 'bg-stone-400'
        }`}
      />
      {isOnline ? `${t('nav.onlineUntil')} ${untilText}` : t('nav.goOnline')}
    </button>
  );
}
