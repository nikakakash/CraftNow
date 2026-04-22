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
} from "./types";

export class ApiError extends Error {
  status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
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

let refreshInFlight: Promise<string | null> | null = null;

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

  if (!res.ok) {
    let message = res.statusText;
    try {
      const body = await res.json();
      message = body.error || body.message || body.title || message;
    } catch {
      // ignore parse errors
    }
    throw new ApiError(res.status, message);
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
    // Throw in English; callers translate at the UI layer.
    throw new ApiError(res.status, "File upload failed");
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
    my: () => apiFetch<BookingDto[]>("/bookings/my"),
    get: (id: string) => apiFetch<BookingDto>(`/bookings/${id}`),
    updateStatus: (id: string, data: UpdateBookingStatusRequest) =>
      apiFetch<void>(`/bookings/${id}/status`, {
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
    my: () => apiFetch<JobRequestDto[]>("/jobrequests/my"),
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
    acceptBid: (jobId: string, bidId: string) =>
      apiFetch<void>(`/jobrequests/${jobId}/bids/${bidId}/accept`, {
        method: "POST",
      }),
    complete: (jobId: string) =>
      apiFetch<void>(`/jobrequests/${jobId}/complete`, {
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
    list: (craftsmanId: string) =>
      apiFetch<ReviewDto[]>(`/craftsmen/${craftsmanId}/reviews`),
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
    bookings: (params?: { status?: number; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.status !== undefined) q.set('status', String(params.status));
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<any>>(`/admin/bookings${qs ? `?${qs}` : ''}`);
    },
    updateBookingStatus: (id: string, status: number) =>
      apiFetch<void>(`/admin/bookings/${id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) }),
    jobs: (params?: { status?: number; trade?: number; page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.status !== undefined) q.set('status', String(params.status));
      if (params?.trade !== undefined) q.set('trade', String(params.trade));
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<any>>(`/admin/jobs${qs ? `?${qs}` : ''}`);
    },
    deleteJob: (id: string) => apiFetch<void>(`/admin/jobs/${id}`, { method: 'DELETE' }),
    reviews: (params?: { page?: number; pageSize?: number }) => {
      const q = new URLSearchParams();
      if (params?.page) q.set('page', String(params.page));
      if (params?.pageSize) q.set('pageSize', String(params.pageSize));
      const qs = q.toString();
      return apiFetch<PaginatedResponse<any>>(`/admin/reviews${qs ? `?${qs}` : ''}`);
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
  },
};
