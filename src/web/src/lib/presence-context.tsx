'use client';

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { api, AUTH_LOGOUT_EVENT } from './api';
import { API_BASE } from './constants';
import { useAuth } from './auth-context';
import { UserRole } from './types';

// 5-min heartbeat interval. Each heartbeat resets the server-side TTL to
// `now + 15 min`, so craftsmen stay visible as long as the tab is awake and
// the browser keeps firing our interval (iOS Safari throttles backgrounded
// tabs — see CLAUDE.md known-limitations for discussion).
const HEARTBEAT_MS = 5 * 60 * 1000;

interface PresenceContextValue {
  isOnline: boolean;
  onlineUntil: Date | null;
  error: string | null;
  goOnline: () => Promise<void>;
  goOffline: () => Promise<void>;
}

const PresenceContext = createContext<PresenceContextValue | null>(null);

/**
 * Fetches the craftsman's current geolocation and POSTs it to /presence.
 * Returns the estimated OnlineUntil (now + 15 min) or null on failure.
 */
async function heartbeat(): Promise<Date | null> {
  if (!navigator.geolocation) return null;

  const coord = await new Promise<GeolocationPosition | null>((resolve) => {
    navigator.geolocation.getCurrentPosition(
      (pos) => resolve(pos),
      () => resolve(null),
      { enableHighAccuracy: true, timeout: 10_000, maximumAge: 60_000 },
    );
  });

  if (!coord) return null;

  try {
    await api.craftsmen.presence(coord.coords.latitude, coord.coords.longitude);
    return new Date(Date.now() + 15 * 60 * 1000);
  } catch {
    return null;
  }
}

export function PresenceProvider({ children }: { children: ReactNode }) {
  const { user, token } = useAuth();
  const [isOnline, setIsOnline] = useState(false);
  const [onlineUntil, setOnlineUntil] = useState<Date | null>(null);
  const [error, setError] = useState<string | null>(null);
  const intervalRef = useRef<number | null>(null);

  const clearHeartbeat = useCallback(() => {
    if (intervalRef.current !== null) {
      window.clearInterval(intervalRef.current);
      intervalRef.current = null;
    }
  }, []);

  const goOnline = useCallback(async () => {
    setError(null);
    if (!navigator.geolocation) {
      setError('Location not available');
      return;
    }

    const newUntil = await heartbeat();
    if (!newUntil) {
      // Either the browser denied permission or the POST failed. Either way,
      // per design decision #4 we stay offline rather than falling back.
      setError('Location access denied');
      return;
    }

    setIsOnline(true);
    setOnlineUntil(newUntil);

    // Kick off the 5-min heartbeat. Failed heartbeats don't auto-logout —
    // the server's 15-min TTL will handle stale clients; failures just mean
    // the next tick might catch up or the craftsman will drift offline.
    clearHeartbeat();
    intervalRef.current = window.setInterval(async () => {
      const nextUntil = await heartbeat();
      if (nextUntil) setOnlineUntil(nextUntil);
    }, HEARTBEAT_MS);
  }, [clearHeartbeat]);

  const goOffline = useCallback(async () => {
    clearHeartbeat();
    setIsOnline(false);
    setOnlineUntil(null);
    setError(null);
    try {
      await api.craftsmen.presenceOffline();
    } catch {
      // Fire-and-forget; the 15-min TTL will catch up server-side.
    }
  }, [clearHeartbeat]);

  // Auto-clean up the heartbeat when the user logs out or the component unmounts.
  useEffect(() => {
    if (!user || !token) {
      clearHeartbeat();
      setIsOnline(false);
      setOnlineUntil(null);
      setError(null);
    }
  }, [user, token, clearHeartbeat]);

  // M19: same reset path, but fired synchronously on explicit logout rather
  // than waiting for the [user, token] effect to rerun. Also fires the
  // offline beacon so the craftsman drops off the map immediately — we
  // don't want their pin lingering during a user-swap on the same device.
  useEffect(() => {
    if (typeof window === 'undefined') return;
    const onLogout = () => {
      clearHeartbeat();
      setIsOnline(false);
      setOnlineUntil(null);
      setError(null);
      // Best-effort; server-side TTL is the backstop and the auth-context
      // has already dropped the token from localStorage by the time this
      // fires, so the request will likely 401 anyway. Harmless either way.
      api.craftsmen.presenceOffline().catch(err =>
        console.warn('[presence] offline beacon on logout failed:', err),
      );
    };
    window.addEventListener(AUTH_LOGOUT_EVENT, onLogout);
    return () => window.removeEventListener(AUTH_LOGOUT_EVENT, onLogout);
  }, [clearHeartbeat]);

  // beforeunload: fire a best-effort offline beacon so the craftsman drops
  // off the map immediately on tab close instead of waiting for TTL.
  // sendBeacon is the only API that works reliably during unload; regular
  // fetch gets cancelled when the page navigates.
  useEffect(() => {
    if (typeof window === 'undefined') return;
    if (!user || user.role !== UserRole.Craftsman) return;

    const handleUnload = () => {
      if (!isOnline) return;
      const storedToken = localStorage.getItem('token');
      if (!storedToken) return;
      // sendBeacon doesn't let us set headers, so we encode the token as a blob
      // with a content-type hint and rely on the server's Authorization header
      // parser. The Beacon API unfortunately only supports Authorization via
      // keepalive fetch with headers — falling back to that.
      try {
        fetch(`${API_BASE}/craftsmen/me/presence/offline`, {
          method: 'POST',
          keepalive: true,
          headers: { Authorization: `Bearer ${storedToken}` },
        }).catch(() => {});
      } catch {
        // swallow — the 15-min TTL is the backstop
      }
    };

    window.addEventListener('beforeunload', handleUnload);
    return () => window.removeEventListener('beforeunload', handleUnload);
  }, [user, isOnline]);

  return (
    <PresenceContext.Provider value={{ isOnline, onlineUntil, error, goOnline, goOffline }}>
      {children}
    </PresenceContext.Provider>
  );
}

export function usePresence(): PresenceContextValue {
  const ctx = useContext(PresenceContext);
  if (!ctx) throw new Error('usePresence must be used within PresenceProvider');
  return ctx;
}
