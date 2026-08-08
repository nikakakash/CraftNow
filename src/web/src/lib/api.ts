import { API_BASE } from "./constants";
import type {
  AuthResponse,
  LoginRequest,
  RegisterRequest,
  UpdateProfileRequest,
  ChangePasswordRequest,
  CraftsmanProfile,
  CraftsmanMapPin,
  PaginatedResponse,
  BookingDto,
  CreateBookingRequest,
  UpdateBookingStatusRequest,
  JobRequestDto,
  CreateJobRequestDto,
  CreateBidRequest,
  CreateReviewRequest,
  ReviewDto,
  TradeType,
  AdminStatsDto,
  AdminUserDto,
  AdminUpdateUserRequest,
  AdminBookingDto,
  AdminJobDto,
  AdminReviewDto,
  ConversationDto,
  MessageDto,
  SendMessageRequest,
  AuditEntryDto,
  AnalyticsDto,
  CustomerCrmDto,
  NotificationDto,
  PaymentDto,
  CreatePaymentRequest,
  RefundRequestDto,
  QuoteDto,
  CreateQuoteRequest,
  AvailabilitySlotDto,
  SetAvailabilityRequest,
  TimeOffDto,
  CreateTimeOffRequest,
  ReferralCodeDto,
  CreditBalanceDto,
  CreditTransactionDto,
  CreditPackInfoDto,
  PurchaseCreditsResponse,
  ReconcilePurchaseResponse,
  CreditPackType,
} from "./types";

export class ApiError extends Error {
  status: number;
  /**
   * Original technical message from the server (or HTTP statusText fallback).
   * For console logging / observability only — NEVER render this to the user.
   * The user-facing version lives on <c>.message</c>.
   */
  detail: string;
  /**
   * <c>true</c> when <c>.message</c> is a generic status-class fallback
   * (e.g. "Some of the information you entered isn't valid."), <c>false</c>
   * when the server returned an explicit user-facing message we passed
   * through (e.g. "Email already in use").
   *
   * Components using <c>useErrorMessage</c> consult this flag: canned
   * messages get swapped for the localized translation, server-curated
   * messages are shown as-is so we don't lose specificity.
   */
  isCanned: boolean;

  constructor(status: number, message: string, detail: string, isCanned: boolean) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.detail = detail;
    this.isCanned = isCanned;
  }
}

/**
 * Translate an HTTP error response into a string safe to show in the UI.
 *
 * The backend returns three different shapes that all need handling:
 *   1. <c>{ error: "..." }</c>           — controller-curated user message (preferred).
 *   2. <c>{ message: "..." }</c>         — same intent, different field name.
 *   3. <c>{ title, detail, status, ... }</c>  — ASP.NET ProblemDetails. <c>title</c>
 *      is generic ("An error occurred while processing your request.") and
 *      <c>detail</c> can leak server internals. Both must be ignored.
 *   4. <c>{ errors: { Field: ["msg"] } }</c>  — model-validation failure (DataAnnotations).
 *
 * Rules:
 *   - 5xx → ALWAYS canned. The body of a 500 is by definition untrusted; this
 *     is where ProblemDetails leaks live.
 *   - 4xx → prefer <c>error</c>/<c>message</c> if present and short, else fall
 *     back to a status-class message.
 *   - Length is capped at 300 chars so a stray exception trace can't bloat a toast.
 */
interface UserFacingResult {
  message: string;
  /** True when message is a generic status-class fallback (translation candidate). */
  isCanned: boolean;
}

function userFacingMessage(status: number, body: unknown): UserFacingResult {
  // 5xx: never trust the body. ProblemDetails titles like "An error occurred
  // while processing your request." are user-hostile, and any unhandled
  // exception text would leak backend internals. Always canned.
  if (status >= 500) {
    return {
      message: "Something went wrong on our end. Please try again in a moment.",
      isCanned: true,
    };
  }

  // 4xx: prefer explicit user-facing fields. Both `error` and `message` are
  // used by our controllers (verified across AuthController, FilesController,
  // QuotesController, MessagesController, PaymentsController, ReferralsController).
  // These are server-curated and intentionally specific — pass them through.
  if (body && typeof body === "object") {
    const candidate =
      (body as { error?: unknown }).error ??
      (body as { message?: unknown }).message;
    if (
      typeof candidate === "string" &&
      candidate.trim().length > 0 &&
      candidate.length <= 300 &&
      // Filter out ProblemDetails leak: title sometimes lands in `message`
      // when middleware is reformatting. The exact phrase is the giveaway.
      !candidate.startsWith("An error occurred")
    ) {
      return { message: candidate, isCanned: false };
    }

    // ASP.NET model-validation: { errors: { Field: ["msg"] } } — surface the
    // first message we find. Server-side validation messages are themselves
    // user-curated copy, so treat as not-canned (don't override with i18n).
    const errors = (body as { errors?: Record<string, unknown> }).errors;
    if (errors && typeof errors === "object") {
      for (const messages of Object.values(errors)) {
        if (Array.isArray(messages) && typeof messages[0] === "string") {
          return { message: messages[0], isCanned: false };
        }
      }
    }
  }

  // Fallback canned messages by status class. Phrased for a non-technical
  // audience. These are the candidates for translation: components that
  // render via useErrorMessage will swap them for the localized copy.
  // Engineers without that helper still get sensible English defaults.
  const canned = ((): string => {
    switch (status) {
      case 400: return "Some of the information you entered isn't valid.";
      case 401: return "Your session has expired. Please sign in again.";
      case 403: return "You don't have permission to do that.";
      case 404: return "We couldn't find what you were looking for.";
      case 409: return "That action conflicts with the current state. Try refreshing the page.";
      case 413: return "That file is too large.";
      case 415: return "That file type isn't supported.";
      case 422: return "Some of the information you entered isn't valid.";
      case 429: return "Too many requests. Please wait a moment and try again.";
      default:  return "Something went wrong. Please try again.";
    }
  })();
  return { message: canned, isCanned: true };
}

/**
 * Event dispatched on <c>window</c> when the refresh token has failed (expired,
 * revoked, server-side user deleted, etc.) and the session is unrecoverable.
 * <see cref="AuthProvider"/> listens and clears state + redirects to login.
 */
export const AUTH_EXPIRED_EVENT = "auth:expired";

/**
 * Event dispatched on <c>window</c> when the user explicitly logs out (clicks
 * the logout button). Distinct from <see cref="AUTH_EXPIRED_EVENT"/>: no
 * redirect happens (the caller decides where to navigate), and providers
 * should immediately wipe per-session state so that if user B logs in on the
 * same device they don't see A's cached unread counts, presence state, or
 * notification list. M19 in the security audit.
 */
export const AUTH_LOGOUT_EVENT = "auth:logout";

/**
 * Event dispatched after a successful token refresh. The new access token is
 * already in localStorage; listeners (e.g. AuthProvider) should re-decode it
 * so in-memory user state (verificationStatus, isVerified, etc.) stays current.
 */
export const AUTH_REFRESHED_EVENT = "auth:refreshed";

let refreshInFlight: Promise<string | null> | null = null;

/**
 * Parse an HTTP <c>Retry-After</c> header into a millisecond delay.
 * Per RFC 7231 the value can be either:
 *   - delta-seconds (e.g. <c>"30"</c>)
 *   - HTTP-date (e.g. <c>"Wed, 21 Oct 2026 07:28:00 GMT"</c>)
 * Returns 0 when the header is missing, malformed, or in the past.
 */
function parseRetryAfter(header: string | null): number {
  if (!header) return 0;
  const seconds = Number(header);
  if (Number.isFinite(seconds)) return Math.max(0, seconds * 1000);
  const date = Date.parse(header);
  if (!Number.isNaN(date)) return Math.max(0, date - Date.now());
  return 0;
}

const sleep = (ms: number) => new Promise<void>(r => setTimeout(r, ms));

/**
 * Cap on how long apiFetch will block a user-initiated request waiting for
 * the limiter window to slide. Beyond this we just throw so the UI can
 * surface the toast and let the user choose to retry. 5s is a balance:
 * long enough to absorb the typical fixed-window edge case (where
 * Retry-After is small because we're at the tail of a window), short
 * enough that nobody stares at a frozen button.
 */
const MAX_AUTO_RETRY_WAIT_MS = 5_000;

/**
 * Exchanges the stored refresh token for a fresh access token. Singleton-promise:
 * concurrent 401s from multiple in-flight requests all await the same refresh,
 * preventing races where the first refresh rotates the token before the second
 * can use it (Cursor's backend rotates on every refresh).
 *
 * On failure: storage is cleared and <see cref="AUTH_EXPIRED_EVENT"/> fires so
 * the UI can reset. Returns <c>null</c>; callers should surface a normal 401 to the user.
 */
export async function attemptRefresh(): Promise<string | null> {
  if (typeof window === "undefined") return null;
  const refreshToken = localStorage.getItem("refreshToken");
  if (!refreshToken) return null;

  if (!refreshInFlight) {
    refreshInFlight = (async () => {
      try {
        const res = await fetch(`${API_BASE}/auth/refresh`, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ refreshToken }),
        });
        if (!res.ok) {
          localStorage.removeItem("token");
          localStorage.removeItem("refreshToken");
          window.dispatchEvent(new Event(AUTH_EXPIRED_EVENT));
          return null;
        }
        const body = (await res.json()) as {
          accessToken?: string;
          token?: string;
          refreshToken?: string;
        };
        const newAccess = body.accessToken ?? body.token ?? null;
        if (newAccess) localStorage.setItem("token", newAccess);
        if (body.refreshToken)
          localStorage.setItem("refreshToken", body.refreshToken);
        // Notify AuthProvider so in-memory user state (verificationStatus,
        // roles, etc.) is re-decoded from the fresh JWT claims.
        if (newAccess) window.dispatchEvent(new Event(AUTH_REFRESHED_EVENT));
        return newAccess;
      } catch {
        // Network failure during refresh. Don't clear storage — the user may be
        // offline, not logged out. Next request will try again.
        return null;
      } finally {
        refreshInFlight = null;
      }
    })();
  }

  return refreshInFlight;
}

/**
 * Returns a non-expired access token, refreshing if the stored one is near
 * expiry (within 30s) or already dead. Used by code paths that can't rely on
 * the REST 401-retry interceptor — notably SignalR, which attaches the token
 * at negotiate time and has no cheap retry-with-new-token semantics.
 */
export async function getValidAccessToken(): Promise<string | null> {
  if (typeof window === "undefined") return null;
  const stored = localStorage.getItem("token");
  if (!stored) return null;

  try {
    const payload = JSON.parse(atob(stored.split(".")[1]));
    const expMs = typeof payload.exp === "number" ? payload.exp * 1000 : 0;
    // Refresh if dead or within 30s of dying — covers network round-trip + clock skew.
    if (expMs - Date.now() > 30_000) return stored;
  } catch {
    // Unparseable token: let attemptRefresh decide what to do with it.
  }

  return await attemptRefresh();
}

async function apiFetch<T>(
  path: string,
  options: RequestInit = {},
  retry = true
): Promise<T> {
  const token =
    typeof window !== "undefined" ? localStorage.getItem("token") : null;

  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...(options.headers as Record<string, string>),
  };

  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }

  const res = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
  });

  if (res.status === 401 && retry && token && !path.startsWith("/auth/")) {
    const newToken = await attemptRefresh();
    if (newToken) {
      return apiFetch<T>(path, options, false);
    }
  }

  // 429: server sets Retry-After per RFC 6585. If it's a short wait we
  // absorb it transparently (single retry, same shape as the 401 path);
  // longer waits we surface as an error so the UI can show a toast rather
  // than blocking the user behind a spinner. The MAX_AUTO_RETRY_WAIT_MS
  // ceiling protects against pathologically long values.
  if (res.status === 429 && retry) {
    const wait = parseRetryAfter(res.headers.get("Retry-After"));
    if (wait > 0 && wait <= MAX_AUTO_RETRY_WAIT_MS) {
      await sleep(wait);
      return apiFetch<T>(path, options, false);
    }
  }

  if (!res.ok) {
    // Parse the body once so we can build BOTH a user-facing message (shown
    // in toasts / error fields) and a technical detail (logged to console
    // for debugging / observability). Never the same string for both —
    // ProblemDetails titles, raw exception messages, and backend-internal
    // text must never reach the UI.
    let body: unknown = null;
    let rawDetail = res.statusText;
    try {
      body = await res.json();
      if (body && typeof body === "object") {
        const cand = (body as { error?: unknown; message?: unknown; title?: unknown; detail?: unknown });
        const detail = cand.error ?? cand.message ?? cand.detail ?? cand.title;
        if (typeof detail === "string" && detail.length > 0) rawDetail = detail;
      }
    } catch {
      // Body wasn't JSON (or was empty). Fine — the canned status message
      // will carry the UX, statusText carries the detail.
    }
    const { message, isCanned } = userFacingMessage(res.status, body);
    if (process.env.NODE_ENV !== "production") {
      // Surface the raw detail in dev so engineers see what the server actually
      // said without that text leaking to end users.
      console.warn(`[api] ${res.status} ${path} →`, rawDetail);
    }
    throw new ApiError(res.status, message, rawDetail, isCanned);
  }

  if (res.status === 204) {
    return undefined as T;
  }

  return res.json() as Promise<T>;
}

async function apiUpload(file: File, type: string = "jobs"): Promise<string> {
  const token =
    typeof window !== "undefined" ? localStorage.getItem("token") : null;

  const formData = new FormData();
  formData.append("file", file);

  const res = await fetch(`${API_BASE}/files/upload?type=${type}`, {
    method: "POST",
    headers: token ? { Authorization: `Bearer ${token}` } : {},
    body: formData,
  });

  if (!res.ok) {
    // Same sanitization contract as apiFetch — surface a user-friendly
    // message, stash the raw detail for dev logging only.
    let body: unknown = null;
    let rawDetail = res.statusText;
    try {
      body = await res.json();
      if (body && typeof body === "object") {
        const cand = (body as { error?: unknown; message?: unknown; title?: unknown; detail?: unknown });
        const detail = cand.error ?? cand.message ?? cand.detail ?? cand.title;
        if (typeof detail === "string" && detail.length > 0) rawDetail = detail;
      }
    } catch {
      // empty / non-JSON body
    }
    const { message, isCanned } = userFacingMessage(res.status, body);
    if (process.env.NODE_ENV !== "production") {
      console.warn(`[api] ${res.status} upload →`, rawDetail);
    }
    throw new ApiError(res.status, message, rawDetail, isCanned);
  }

  const data = await res.json();
  return data.url;
}

export const api = {
  auth: {
    login: (data: LoginRequest) =>
      apiFetch<AuthResponse>("/auth/login", {
        method: "POST",
        body: JSON.stringify(data),
      }),
    register: (data: RegisterRequest) =>
      apiFetch<AuthResponse>("/auth/register", {
        method: "POST",
        body: JSON.stringify(data),
      }),
    refresh: (refreshToken: string) =>
      apiFetch<AuthResponse>("/auth/refresh", {
        method: "POST",
        body: JSON.stringify({ refreshToken }),
      }),
    logout: (refreshToken: string) =>
      apiFetch<void>("/auth/logout", {
        method: "POST",
        body: JSON.stringify({ refreshToken }),
      }),
    updateProfile: (data: UpdateProfileRequest) =>
      apiFetch<void>("/auth/profile", {
        method: "PATCH",
        body: JSON.stringify(data),
      }),
    changePassword: (data: ChangePasswordRequest) =>
      apiFetch<void>("/auth/change-password", {
        method: "POST",
        body: JSON.stringify(data),
      }),
    forgotPassword: (email: string) =>
      apiFetch<{ message: string }>("/auth/forgot-password", {
        method: "POST",
        body: JSON.stringify({ email }),
      }),
    resetPassword: (data: { email: string; token: string; newPassword: string }) =>
      apiFetch<{ message: string }>("/auth/reset-password", {
        method: "POST",
        body: JSON.stringify(data),
      }),
    deleteAccount: (password: string) =>
      apiFetch<{ message: string }>("/auth/delete-account", {
        method: "POST",
        body: JSON.stringify({ password }),
      }),
  },

  craftsmen: {
    list: (params?: { trade?: TradeType; search?: string; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.trade) q.set("trade", String(params.trade));
      if (params?.search) q.set("search", params.search);
      if (params?.page) q.set("page", String(params.page));
      if (params?.pageSize) q.set("pageSize", String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<CraftsmanProfile>>(
        `/craftsmen${qs ? `?${qs}` : ""}`
      );
    },
    get: (id: string) => apiFetch<CraftsmanProfile>(`/craftsmen/${id}`),

    /** Public discovery-map pins. Unpaginated. Anonymous callers allowed. */
    mapPins: (params?: { trade?: TradeType; verifiedOnly?: boolean; availableOnly?: boolean }) => {
      const q = new URLSearchParams();
      if (params?.trade) q.set("trade", String(params.trade));
      if (params?.verifiedOnly) q.set("verifiedOnly", "true");
      if (params?.availableOnly) q.set("availableOnly", "true");
      const qs = q.toString();
      return apiFetch<CraftsmanMapPin[]>(`/craftsmen/map${qs ? `?${qs}` : ""}`);
    },

    /** Craftsman heartbeat — POSTs current GPS coord, server TTL refreshes to 15 min. */
    presence: (latitude: number, longitude: number) =>
      apiFetch<void>("/craftsmen/me/presence", {
        method: "POST",
        body: JSON.stringify({ latitude, longitude }),
      }),

    /** Explicit toggle-off. Also called via sendBeacon on tab close. */
    presenceOffline: () =>
      apiFetch<void>("/craftsmen/me/presence/offline", { method: "POST" }),
  },

  bookings: {
    create: (data: CreateBookingRequest) =>
      apiFetch<BookingDto>("/bookings", {
        method: "POST",
        body: JSON.stringify(data),
      }),
    my: (params?: { page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.page) q.set("page", String(params.page));
      if (params?.pageSize) q.set("pageSize", String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<BookingDto>>(
        `/bookings/my${qs ? `?${qs}` : ""}`
      );
    },
    get: (id: string) => apiFetch<BookingDto>(`/bookings/${id}`),
    /** Returns the updated booking — the endpoint has always sent it back; the old
     *  `void` typing just hid it, forcing callers to refetch the whole list. */
    updateStatus: (id: string, data: UpdateBookingStatusRequest) =>
      apiFetch<BookingDto>(`/bookings/${id}/status`, {
        method: "PATCH",
        body: JSON.stringify(data),
      }),
  },

  jobs: {
    list: (params?: { trade?: TradeType; search?: string; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.trade) q.set("trade", String(params.trade));
      if (params?.search) q.set("search", params.search);
      if (params?.page) q.set("page", String(params.page));
      if (params?.pageSize) q.set("pageSize", String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<JobRequestDto>>(
        `/jobrequests${qs ? `?${qs}` : ""}`
      );
    },
    get: (id: string) => apiFetch<JobRequestDto>(`/jobrequests/${id}`),
    my: (params?: { page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.page) q.set("page", String(params.page));
      if (params?.pageSize) q.set("pageSize", String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<JobRequestDto>>(
        `/jobrequests/my${qs ? `?${qs}` : ""}`
      );
    },
    create: (data: CreateJobRequestDto) =>
      apiFetch<JobRequestDto>("/jobrequests", {
        method: "POST",
        body: JSON.stringify(data),
      }),
    bid: (jobId: string, data: CreateBidRequest) =>
      apiFetch<void>(`/jobrequests/${jobId}/bids`, {
        method: "POST",
        body: JSON.stringify(data),
      }),
    // Client sends an offer to one selected applicant.
    sendOffer: (jobId: string, bidId: string) =>
      apiFetch<JobRequestDto>(`/jobrequests/${jobId}/bids/${bidId}/offer`, {
        method: "POST",
      }),
    // Craftsman accepts (charges coins, reveals contact) or declines the offer.
    respondToOffer: (jobId: string, bidId: string, accept: boolean) =>
      apiFetch<JobRequestDto>(`/jobrequests/${jobId}/bids/${bidId}/respond`, {
        method: "POST",
        body: JSON.stringify({ accept }),
      }),
    /** Returns the updated job — lets callers splice it in instead of refetching. */
    complete: (jobId: string) =>
      apiFetch<JobRequestDto>(`/jobrequests/${jobId}/complete`, {
        method: "POST",
      }),
    delete: (jobId: string) =>
      apiFetch<void>(`/jobrequests/${jobId}`, {
        method: "DELETE",
      }),
  },

  favorites: {
    toggle: (craftsmanId: string) =>
      apiFetch<{ isFavorited: boolean }>(`/favorites/${craftsmanId}`, {
        method: "POST",
      }),
    list: () => apiFetch<CraftsmanProfile[]>("/favorites"),
  },

  reviews: {
    list: (craftsmanId: string, params?: { page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.page) q.set("page", String(params.page));
      if (params?.pageSize) q.set("pageSize", String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<ReviewDto>>(
        `/craftsmen/${craftsmanId}/reviews${qs ? `?${qs}` : ""}`
      );
    },
    create: (craftsmanId: string, data: CreateReviewRequest) =>
      apiFetch<void>(`/craftsmen/${craftsmanId}/reviews`, {
        method: "POST",
        body: JSON.stringify(data),
      }),
  },

  files: {
    upload: apiUpload,
  },

  referrals: {
    mine: () => apiFetch<ReferralCodeDto>('/referrals/me'),
    myRedemptions: () => apiFetch<ReferralCodeDto[]>('/referrals/me/redemptions'),
    redeem: (code: string) =>
      apiFetch<{ code: string; reward: number; currency: string }>('/referrals/redeem', {
        method: 'POST',
        body: JSON.stringify({ code }),
      }),
  },

  availability: {
    getFor: (craftsmanId: string) =>
      apiFetch<AvailabilitySlotDto[]>(`/availability/craftsmen/${craftsmanId}`),
    setMine: (data: SetAvailabilityRequest) =>
      apiFetch<void>('/availability/me', { method: 'PUT', body: JSON.stringify(data) }),
    myTimeOff: () => apiFetch<TimeOffDto[]>('/availability/me/time-off'),
    createTimeOff: (data: CreateTimeOffRequest) =>
      apiFetch<TimeOffDto>('/availability/me/time-off', {
        method: 'POST',
        body: JSON.stringify(data),
      }),
    deleteTimeOff: (id: string) =>
      apiFetch<void>(`/availability/me/time-off/${id}`, { method: 'DELETE' }),
  },

  quotes: {
    create: (data: CreateQuoteRequest) =>
      apiFetch<QuoteDto>('/quotes', { method: 'POST', body: JSON.stringify(data) }),
    get: (id: string) => apiFetch<QuoteDto>(`/quotes/${id}`),
    mineAsCraftsman: () => apiFetch<QuoteDto[]>('/quotes/mine/craftsman'),
    mineAsCustomer: () => apiFetch<QuoteDto[]>('/quotes/mine/customer'),
    send: (id: string) => apiFetch<QuoteDto>(`/quotes/${id}/send`, { method: 'POST' }),
    accept: (id: string) => apiFetch<QuoteDto>(`/quotes/${id}/accept`, { method: 'POST' }),
    reject: (id: string) => apiFetch<QuoteDto>(`/quotes/${id}/reject`, { method: 'POST' }),
    pdfUrl: (id: string) => `${API_BASE}/quotes/${id}/pdf`,
  },

  payments: {
    create: (data: CreatePaymentRequest) =>
      apiFetch<PaymentDto>('/payments', { method: 'POST', body: JSON.stringify(data) }),
    get: (id: string) => apiFetch<PaymentDto>(`/payments/${id}`),
    listForBooking: (bookingId: string) =>
      apiFetch<PaymentDto[]>(`/payments/booking/${bookingId}`),
    my: () => apiFetch<PaymentDto[]>('/payments/my'),
    requestRefund: (data: RefundRequestDto) =>
      apiFetch<{ id: string; status: string }>('/payments/refund', {
        method: 'POST',
        body: JSON.stringify(data),
      }),
  },

  notifications: {
    list: (take = 50) => apiFetch<NotificationDto[]>(`/notifications?take=${take}`),
    unreadCount: () => apiFetch<{ count: number }>('/notifications/unread-count'),
    markRead: (id: string) => apiFetch<void>(`/notifications/${id}/read`, { method: 'POST' }),
    markAllRead: () => apiFetch<void>('/notifications/read-all', { method: 'POST' }),
  },

  messages: {
    conversations: () => apiFetch<ConversationDto[]>('/messages/conversations'),
    conversation: (otherUserId: string) => apiFetch<{ conversationId: string; messages: MessageDto[] }>(`/messages/conversations/${otherUserId}`),
    send: (data: SendMessageRequest) => apiFetch<MessageDto>('/messages/send', { method: 'POST', body: JSON.stringify(data) }),
    unreadCount: () => apiFetch<{ count: number }>('/messages/unread-count'),
    markAsRead: (conversationId: string) => apiFetch<void>(`/messages/conversations/${conversationId}/read`, { method: 'POST' }),
  },

  admin: {
    stats: () => apiFetch<AdminStatsDto>('/admin/stats'),
    users: (params?: { role?: string; search?: string; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.role) q.set('role', params.role);
      if (params?.search) q.set('search', params.search);
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<AdminUserDto>>(`/admin/users${qs ? `?${qs}` : ''}`);
    },
    getUser: (id: string) => apiFetch<AdminUserDto>(`/admin/users/${id}`),
    updateUser: (id: string, data: AdminUpdateUserRequest) =>
      apiFetch<void>(`/admin/users/${id}`, { method: 'PATCH', body: JSON.stringify(data) }),
    deleteUser: (id: string) => apiFetch<void>(`/admin/users/${id}`, { method: 'DELETE' }),
    makeAdmin: (id: string) => apiFetch<void>(`/admin/users/${id}/make-admin`, { method: 'POST' }),
    bookings: (params?: { status?: number; search?: string; sortBy?: string; sortDir?: string; dateFrom?: string; dateTo?: string; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.status !== undefined) q.set('status', String(params.status));
      if (params?.search) q.set('search', params.search);
      if (params?.sortBy) q.set('sortBy', params.sortBy);
      if (params?.sortDir) q.set('sortDir', params.sortDir);
      if (params?.dateFrom) q.set('dateFrom', params.dateFrom);
      if (params?.dateTo) q.set('dateTo', params.dateTo);
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<AdminBookingDto>>(`/admin/bookings${qs ? `?${qs}` : ''}`);
    },
    updateBookingStatus: (id: string, status: number) =>
      apiFetch<void>(`/admin/bookings/${id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) }),
    jobs: (params?: { status?: number; trade?: number; search?: string; sortBy?: string; sortDir?: string; dateFrom?: string; dateTo?: string; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.status !== undefined) q.set('status', String(params.status));
      if (params?.trade !== undefined) q.set('trade', String(params.trade));
      if (params?.search) q.set('search', params.search);
      if (params?.sortBy) q.set('sortBy', params.sortBy);
      if (params?.sortDir) q.set('sortDir', params.sortDir);
      if (params?.dateFrom) q.set('dateFrom', params.dateFrom);
      if (params?.dateTo) q.set('dateTo', params.dateTo);
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<AdminJobDto>>(`/admin/jobs${qs ? `?${qs}` : ''}`);
    },
    deleteJob: (id: string) => apiFetch<void>(`/admin/jobs/${id}`, { method: 'DELETE' }),
    reviews: (params?: { search?: string; minRating?: number; sortBy?: string; sortDir?: string; dateFrom?: string; dateTo?: string; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.search) q.set('search', params.search);
      if (params?.minRating !== undefined) q.set('minRating', String(params.minRating));
      if (params?.sortBy) q.set('sortBy', params.sortBy);
      if (params?.sortDir) q.set('sortDir', params.sortDir);
      if (params?.dateFrom) q.set('dateFrom', params.dateFrom);
      if (params?.dateTo) q.set('dateTo', params.dateTo);
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<AdminReviewDto>>(`/admin/reviews${qs ? `?${qs}` : ''}`);
    },
    deleteReview: (id: string) => apiFetch<void>(`/admin/reviews/${id}`, { method: 'DELETE' }),
    verifications: (params?: { page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<AdminUserDto>>(`/admin/verifications${qs ? `?${qs}` : ''}`);
    },
    verifyDecision: (userId: string, data: { approved: boolean; reason?: string }) =>
      apiFetch<void>(`/admin/users/${userId}/verify-decision`, { method: 'POST', body: JSON.stringify(data) }),
    analytics: (days = 30) => apiFetch<AnalyticsDto>(`/admin/analytics?days=${days}`),
    customerCrm: (id: string) => apiFetch<CustomerCrmDto>(`/admin/customers/${id}/crm`),
    audit: (params?: { page?: number; pageSize?: number; adminId?: string; targetType?: string }) => {
      const q = new URLSearchParams();
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      if (params?.adminId) q.set('adminId', params.adminId);
      if (params?.targetType) q.set('targetType', params.targetType);
      const qs = q.toString();
      return apiFetch<PaginatedResponse<AuditEntryDto>>(`/admin/audit${qs ? `?${qs}` : ''}`);
    },
    creditBalances: (page = 1, pageSize = 50) =>
      apiFetch<{ items: { craftsmanId: string; craftsmanName: string; balance: number; updatedAt: string }[]; totalCount: number; page: number; pageSize: number }>(
        `/admin/credits?page=${page}&pageSize=${pageSize}`
      ),
    grantCredits: (data: { craftsmanId: string; credits: number; reason?: string }) =>
      apiFetch<CreditBalanceDto>('/admin/credits/grant', { method: 'POST', body: JSON.stringify(data) }),
    deductCredits: (data: { craftsmanId: string; credits: number; reason?: string }) =>
      apiFetch<CreditBalanceDto>('/admin/credits/deduct', { method: 'POST', body: JSON.stringify(data) }),
  },

  credits: {
    packs: () => apiFetch<CreditPackInfoDto[]>('/credits/packs'),
    balance: () => apiFetch<CreditBalanceDto>('/credits/balance'),
    transactions: (page = 1, pageSize = 20) =>
      apiFetch<CreditTransactionDto[]>(`/credits/transactions?page=${page}&pageSize=${pageSize}`),
    purchase: (pack: CreditPackType) =>
      apiFetch<PurchaseCreditsResponse>('/credits/purchase', {
        method: 'POST',
        body: JSON.stringify({ pack }),
      }),
    reconcile: (purchaseId: string) =>
      apiFetch<ReconcilePurchaseResponse>(`/credits/purchase/${purchaseId}/reconcile`, {
        method: 'POST',
      }),
  },

  contact: {
    submit: (data: { name: string; email: string; message: string }) =>
      apiFetch<{ success: boolean }>('/contact', {
        method: 'POST',
        body: JSON.stringify(data),
      }),
  },
};
