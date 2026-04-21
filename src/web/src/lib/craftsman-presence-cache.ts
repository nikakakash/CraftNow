// Tiny localStorage cache for a craftsman's MapPresenceMode enum. Used to avoid
// fetching the profile on every page navigation just to decide whether to
// render the "Go online" toggle in the navbar.
//
// Write-through: the settings UI updates this cache immediately after a
// successful mode save, so the navbar reflects the new state without any
// round-trip. TTL is a safety net for the rare "changed mode on another
// device" case — the laggy device catches up on the next session or after
// the TTL expires.

type PresenceMode = 'Off' | 'Static' | 'Live';

interface CacheEntry {
  mode: PresenceMode;
  savedAt: number; // epoch millis
}

const TTL_MS = 60 * 60 * 1000; // 1 hour — see CLAUDE.md map feature docs for rationale

function storageKey(userId: string): string {
  return `craftnow:presence-mode:${userId}`;
}

/**
 * Reads the cached mode for this user. Returns <c>null</c> if absent, stale,
 * unparseable, or if <c>localStorage</c> isn't available (SSR). Callers should
 * treat a null return as "unknown — fetch from server."
 */
export function getCachedPresenceMode(userId: string): PresenceMode | null {
  if (typeof window === 'undefined') return null;
  try {
    const raw = localStorage.getItem(storageKey(userId));
    if (!raw) return null;
    const parsed = JSON.parse(raw) as CacheEntry;
    if (Date.now() - parsed.savedAt > TTL_MS) return null; // stale
    return parsed.mode;
  } catch {
    // Malformed JSON or localStorage access denied (incognito strict) — treat as miss.
    return null;
  }
}

/**
 * Stores the mode with a fresh timestamp. Call this after a successful server
 * write so the navbar reflects the change on the next render.
 */
export function setCachedPresenceMode(userId: string, mode: PresenceMode): void {
  if (typeof window === 'undefined') return;
  try {
    const entry: CacheEntry = { mode, savedAt: Date.now() };
    localStorage.setItem(storageKey(userId), JSON.stringify(entry));
  } catch {
    // Quota exceeded or storage blocked — cache miss on next read is acceptable.
  }
}

/** Removes this user's cached mode. Call on logout + AUTH_EXPIRED_EVENT. */
export function clearCachedPresenceMode(userId: string): void {
  if (typeof window === 'undefined') return;
  try {
    localStorage.removeItem(storageKey(userId));
  } catch {
    // ignore
  }
}
