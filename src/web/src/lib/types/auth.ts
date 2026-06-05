import type { TradeType, UserRole } from './enums';

export interface AuthResponse {
  userId: string;
  fullName: string;
  role: UserRole;
  /** Short-lived JWT. */
  accessToken: string;
  /** Opaque long-lived token. Used against /auth/refresh. */
  refreshToken?: string;
  /** Access-token lifetime in seconds. */
  expiresInSeconds?: number;
  /** Back-compat alias for accessToken. */
  token: string;
}

export interface LoginRequest {
  phoneOrEmail: string;
  password: string;
}

export interface RegisterRequest {
  firstName: string;
  lastName: string;
  phoneNumber: string;
  email: string;
  password: string;
  role: UserRole;
  trades?: TradeType[];
  bio?: string;
  portfolioUrls?: string[];
}

export interface UpdateProfileRequest {
  firstName?: string;
  lastName?: string;
  bio?: string;
  city?: string;
  phoneNumber?: string;
  /**
   * Set/change the user's email. Undefined = leave unchanged. Used by the
   * email-capture modal that gates legacy users who registered before email
   * became required.
   */
  email?: string;
  /**
   * Craftsman's hourly rate in GEL. Undefined = leave unchanged. Bounded
   * server-side to [0, 10000].
   */
  hourlyRate?: number;
  /**
   * Craftsman's "accepting new work" flag. Undefined = leave unchanged.
   * `true` = green dot visible in search; `false` = appears as "not accepting".
   * Purely manual — accepting a booking/bid does not flip this server-side.
   */
  isAvailable?: boolean;
  profilePhotoUrl?: string;
  trades?: TradeType[];
  availabilityNote?: string;
  portfolioUrls?: string[];
  verificationDocumentUrl?: string;
  availabilitySchedule?: string;
  /**
   * Free-text location query — the backend geocodes it into lat/lng. Empty
   * string explicitly clears the craftsman's service coord; undefined leaves
   * it alone. Used by the "Service location" row in /settings.
   */
  serviceLocationQuery?: string;
  /**
   * Craftsman's map-visibility choice. Undefined = leave unchanged. Switching
   * to "Static" without a coord set server-side returns 400.
   */
  mapPresenceMode?: 'Off' | 'Static' | 'Live';
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}
