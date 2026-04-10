import { API_BASE } from "./constants";
import type {
  AuthResponse,
  LoginRequest,
  RegisterRequest,
  UpdateProfileRequest,
  ChangePasswordRequest,
  CraftsmanProfile,
  PaginatedResponse,
  BookingDto,
  CreateBookingRequest,
  UpdateBookingStatusRequest,
  JobRequestDto,
  CreateJobRequestDto,
  CreateBidRequest,
  CreateReviewRequest,
  TradeType,
} from "./types";

export class ApiError extends Error {
  status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

async function apiFetch<T>(
  path: string,
  options: RequestInit = {}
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
    throw new ApiError(res.status, "ფაილის ატვირთვა ვერ მოხერხდა");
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
  },

  favorites: {
    toggle: (craftsmanId: string) =>
      apiFetch<{ isFavorited: boolean }>(`/favorites/${craftsmanId}`, {
        method: "POST",
      }),
    list: () => apiFetch<CraftsmanProfile[]>("/favorites"),
  },

  reviews: {
    create: (craftsmanId: string, data: CreateReviewRequest) =>
      apiFetch<void>(`/craftsmen/${craftsmanId}/reviews`, {
        method: "POST",
        body: JSON.stringify(data),
      }),
  },

  files: {
    upload: apiUpload,
  },
};
