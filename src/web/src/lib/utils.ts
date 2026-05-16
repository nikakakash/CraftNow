export function formatGEL(amount: number): string {
  return `${amount.toFixed(2)} \u20BE`;
}

export function formatDate(iso: string): string {
  const normalized = iso.endsWith('Z') || iso.includes('+') ? iso : iso + 'Z';
  const date = new Date(normalized);
  return date.toLocaleDateString("ka-GE", {
    year: "numeric",
    month: "long",
    day: "numeric",
  });
}

/** Like formatDate but appends the time (HH:MM) when it's not midnight. */
export function formatDateTime(iso: string): string {
  const normalized = iso.endsWith('Z') || iso.includes('+') ? iso : iso + 'Z';
  const date = new Date(normalized);
  const datePart = date.toLocaleDateString("en-US", {
    year: "numeric",
    month: "short",
    day: "numeric",
  });
  const hours = date.getHours();
  const minutes = date.getMinutes();
  // If time is exactly midnight treat it as "date-only" — the user likely
  // didn't pick a time.
  if (hours === 0 && minutes === 0) return datePart;
  const timePart = date.toLocaleTimeString("en-US", {
    hour: "2-digit",
    minute: "2-digit",
  });
  return `${datePart}, ${timePart}`;
}

export function getInitials(name: string): string {
  return name
    .split(" ")
    .map((w) => w.charAt(0))
    .join("")
    .toUpperCase();
}

export function timeAgo(iso: string, locale: 'ka' | 'en' | 'ru' = 'ka'): string {
  const now = Date.now();
  const normalized = iso.endsWith('Z') || iso.includes('+') ? iso : iso + 'Z';
  const then = new Date(normalized).getTime();
  const seconds = Math.floor((now - then) / 1000);

  if (locale === 'en') {
    if (seconds < 60) return 'just now';
    const minutes = Math.floor(seconds / 60);
    if (minutes < 60) return `${minutes}m ago`;
    const hours = Math.floor(minutes / 60);
    if (hours < 24) return `${hours}h ago`;
    const days = Math.floor(hours / 24);
    if (days < 30) return `${days}d ago`;
    const months = Math.floor(days / 30);
    if (months < 12) return `${months}mo ago`;
    const years = Math.floor(months / 12);
    return `${years}y ago`;
  }

  if (locale === 'ru') {
    if (seconds < 60) return 'только что';
    const minutes = Math.floor(seconds / 60);
    if (minutes < 60) return `${minutes} мин назад`;
    const hours = Math.floor(minutes / 60);
    if (hours < 24) return `${hours} ч назад`;
    const days = Math.floor(hours / 24);
    if (days < 30) return `${days} дн назад`;
    const months = Math.floor(days / 30);
    if (months < 12) return `${months} мес назад`;
    const years = Math.floor(months / 12);
    return `${years} г назад`;
  }

  if (seconds < 60) return 'ახლახან';
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes} წუთის წინ`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours} საათის წინ`;
  const days = Math.floor(hours / 24);
  if (days < 30) return `${days} დღის წინ`;
  const months = Math.floor(days / 30);
  if (months < 12) return `${months} თვის წინ`;
  const years = Math.floor(months / 12);
  return `${years} წლის წინ`;
}

export function cn(...classes: (string | undefined | false | null)[]): string {
  return classes.filter(Boolean).join(" ");
}

import { API_ORIGIN } from "./constants";

/**
 * Resolves a stored image URL for use in <img src>. Prepends the API origin
 * for relative paths (e.g. /uploads/profiles/abc.jpg).
 *
 * H9: refuses anything that isn't http(s) absolute or a relative path starting
 * with "/". Empty string on anything dangerous so a planted `javascript:` /
 * `data:text/html,...` URL degrades to a broken image instead of an XSS vector.
 * The server also rejects these via [SafeUrl] on write, but belt-and-braces.
 */
export function imageUrl(url: string | null | undefined): string {
  if (!url) return "";
  if (url.startsWith("http://") || url.startsWith("https://")) return url;
  if (url.startsWith("//")) return ""; // protocol-relative escape
  if (url.startsWith("/")) return `${API_ORIGIN}${url}`;
  return ""; // any other scheme (javascript:, data:, etc.) — refuse
}

/**
 * M13 — convert a `<input type="date">` value ("YYYY-MM-DD") into an ISO-8601
 * string the backend's `DateTimeOffset` parameter accepts. Browsers treat
 * bare date strings as midnight UTC per the spec, so this anchor is stable
 * regardless of the customer's local timezone. Returns the input unchanged
 * if it's already a full ISO timestamp, or `undefined` for empty input.
 */
export function dateToIso(raw: string | null | undefined): string | undefined {
  if (!raw) return undefined;
  // Full ISO already — pass through.
  if (raw.includes("T")) return raw;
  // Date-only: anchor to midnight UTC. This is the idiomatic browser/JS
  // interpretation — `new Date("2026-05-10").toISOString()` gives the same.
  return `${raw}T00:00:00Z`;
}

/**
 * H8 — guard against open-redirect attacks.
 *
 * Any `?redirect=` query param read from the URL and fed into `router.push()`
 * is attacker-controlled. Without this guard, a phishing link like
 * `https://craftnow.ge/auth/login?redirect=https://evil.com/fake-craftnow`
 * would send a freshly-logged-in user to evil.com with a valid session.
 *
 * A redirect is accepted only if it's a relative path on this site:
 *   - starts with `/`
 *   - does NOT start with `//` (protocol-relative URLs that would escape the origin)
 *   - does NOT start with `/\` (historical IE/Edge quirk)
 *
 * All other inputs fall back to the provided default (typically `/dashboard`).
 * Keep this helper as the single gatekeeper — do not inline the check.
 */
export function safeRedirect(raw: string | null | undefined, fallback = "/"): string {
  if (!raw) return fallback;
  if (!raw.startsWith("/")) return fallback;
  if (raw.startsWith("//")) return fallback;
  if (raw.startsWith("/\\")) return fallback;
  return raw;
}
