"use client";

import {
  createContext,
  useContext,
  useState,
  useEffect,
  useCallback,
  type ReactNode,
} from "react";
import { api, attemptRefresh, AUTH_EXPIRED_EVENT, AUTH_LOGOUT_EVENT, AUTH_REFRESHED_EVENT } from "./api";
import { clearCachedPresenceMode } from "./craftsman-presence-cache";
import { UserRole } from "./types";
import type { LoginRequest, RegisterRequest } from "./types";

export interface AuthUser {
  userId: string;
  fullName: string;
  role: UserRole;
  isAdmin: boolean;
  profilePhotoUrl?: string;
  /**
   * Email from the JWT claim. Empty string for legacy users who registered
   * before email became required — the app gates these users behind an
   * email-capture modal (see <see cref="EmailCaptureGate"/>) until they
   * supply one. New signups always have a real value here.
   */
  email: string;
  /** Verification status from JWT: "None", "Pending", "Approved", "Denied" */
  verificationStatus?: string;
}

interface AuthContextType {
  user: AuthUser | null;
  token: string | null;
  login: (data: LoginRequest) => Promise<void>;
  register: (data: RegisterRequest) => Promise<void>;
  logout: () => void;
  updateProfilePhoto: (url: string) => void;
  /** Patch the in-memory user object (e.g. after a profile name change). */
  updateUser: (patch: Partial<AuthUser>) => void;
  isLoading: boolean;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

function decodeToken(token: string): AuthUser | null {
  try {
    const payload = token.split(".")[1];
    const decoded = JSON.parse(atob(payload));

    // Check expiry
    if (decoded.exp && decoded.exp * 1000 < Date.now()) {
      return null;
    }

    const userId =
      decoded[
        "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"
      ];
    const fullName =
      decoded["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"];
    const roleStr =
      decoded[
        "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
      ];
    // ClaimTypes.Email serializes to this xmlsoap URI in .NET's JWT handler.
    // Older tokens issued before the email claim was added won't have it —
    // default to empty string, which the gate treats as "needs email".
    const emailClaim =
      decoded[
        "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress"
      ] ?? "";

    if (!userId || !fullName || !roleStr) {
      return null;
    }

    // Role claim might be a single string or an array
    const roleClaims = Array.isArray(roleStr) ? roleStr : [roleStr];

    // Check if user is admin
    const isAdmin = roleClaims.some(
      (r: string) => r === "Admin" || r === "3"
    );

    // Determine primary user role (Customer/Craftsman)
    let role: UserRole;
    const nonAdminRoles = roleClaims.filter(
      (r: string) => r !== "Admin" && r !== "3"
    );
    const primaryRole = nonAdminRoles.length > 0 ? nonAdminRoles[0] : roleClaims[0];

    if (primaryRole === "Customer" || primaryRole === "1") {
      role = UserRole.Customer;
    } else if (primaryRole === "Craftsman" || primaryRole === "2") {
      role = UserRole.Craftsman;
    } else if (primaryRole === "Admin" || primaryRole === "3") {
      role = UserRole.Admin;
    } else {
      role = Number(primaryRole) as UserRole;
    }

    const verificationStatus = decoded["verificationStatus"] ?? undefined;

    return { userId, fullName, role, isAdmin, email: emailClaim, verificationStatus };
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [token, setToken] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;

    (async () => {
      const stored = localStorage.getItem("token");
      if (!stored) {
        if (!cancelled) setIsLoading(false);
        return;
      }

      // Fast path: token is still valid, decode and mount.
      let decoded = decodeToken(stored);
      let effectiveToken = stored;

      // Slow path: access token is expired (or malformed). If we have a refresh
      // token, exchange it for a new access token before giving up on the session.
      // This is the key UX improvement — a user opening the app after lunch
      // doesn't land on a login screen as long as their refresh token is still good.
      if (!decoded && localStorage.getItem("refreshToken")) {
        const refreshed = await attemptRefresh();
        if (refreshed) {
          decoded = decodeToken(refreshed);
          effectiveToken = refreshed;
        }
      }

      if (cancelled) return;

      if (decoded) {
        const savedPhoto = localStorage.getItem("profilePhotoUrl");
        if (savedPhoto) decoded.profilePhotoUrl = savedPhoto;
        setToken(effectiveToken);
        setUser(decoded);
      } else {
        // Access token dead AND refresh failed — drop everything we kept.
        localStorage.removeItem("token");
        localStorage.removeItem("refreshToken");
        localStorage.removeItem("profilePhotoUrl");
      }

      setIsLoading(false);
    })();

    return () => { cancelled = true; };
  }, []);

  // Any part of the app (REST interceptor, SignalR factory) can declare the
  // session dead by firing AUTH_EXPIRED_EVENT. We clear in-memory state and
  // redirect once; localStorage has already been cleared by the caller.
  useEffect(() => {
    if (typeof window === "undefined") return;
    const onExpired = () => {
      // Clear the presence-mode cache while we still have the userId.
      if (user?.userId) clearCachedPresenceMode(user.userId);
      setToken(null);
      setUser(null);
      // Full navigation, not a client router push — we want a clean slate and
      // the login page to read ?redirect= from current pathname cleanly.
      const current = window.location.pathname + window.location.search;
      if (!window.location.pathname.startsWith("/auth/")) {
        window.location.href = `/auth/login?redirect=${encodeURIComponent(current)}`;
      }
    };
    window.addEventListener(AUTH_EXPIRED_EVENT, onExpired);
    return () => window.removeEventListener(AUTH_EXPIRED_EVENT, onExpired);
  }, [user]);

  // When a background token refresh succeeds (e.g. ssv mismatch after an admin
  // verification decision), re-decode the JWT so in-memory state picks up the
  // new verificationStatus, isVerified, etc. without a manual page reload.
  useEffect(() => {
    if (typeof window === "undefined") return;
    const onRefreshed = () => {
      const stored = localStorage.getItem("token");
      if (!stored) return;
      const decoded = decodeToken(stored);
      if (decoded) {
        const savedPhoto = localStorage.getItem("profilePhotoUrl");
        if (savedPhoto) decoded.profilePhotoUrl = savedPhoto;
        setToken(stored);
        setUser(decoded);
      }
    };
    window.addEventListener(AUTH_REFRESHED_EVENT, onRefreshed);
    return () => window.removeEventListener(AUTH_REFRESHED_EVENT, onRefreshed);
  }, []);

  const persistSession = (res: {
    accessToken?: string;
    token?: string;
    refreshToken?: string;
  }) => {
    const access = res.accessToken ?? res.token ?? "";
    localStorage.setItem("token", access);
    if (res.refreshToken) {
      localStorage.setItem("refreshToken", res.refreshToken);
    }
    setToken(access);
    setUser(decodeToken(access));
  };

  const login = useCallback(async (data: LoginRequest) => {
    const res = await api.auth.login(data);
    persistSession(res);
  }, []);

  const register = useCallback(async (data: RegisterRequest) => {
    const res = await api.auth.register(data);
    persistSession(res);
  }, []);

  const logout = useCallback(() => {
    const refreshToken = localStorage.getItem("refreshToken");
    if (refreshToken) {
      // Fire and forget — user experience shouldn't block on server revocation.
      api.auth.logout(refreshToken).catch(() => {});
    }
    // Clear the craftsman-presence-mode cache before nulling the user so we
    // still have the userId to scope the key. Safe on customers (cache key
    // simply doesn't exist).
    const prevUserId = user?.userId;
    if (prevUserId) clearCachedPresenceMode(prevUserId);

    localStorage.removeItem("token");
    localStorage.removeItem("refreshToken");
    localStorage.removeItem("profilePhotoUrl");
    setToken(null);
    setUser(null);
    // M19: signal every per-session cache (chat unread counts, notification
    // list, presence heartbeat) to wipe synchronously. The useEffects on
    // [user, token] will also reset on the next render tick — this event is
    // defensive, in case user B logs in before those effects fire and
    // inherits A's state.
    if (typeof window !== "undefined") {
      window.dispatchEvent(new Event(AUTH_LOGOUT_EVENT));
    }
  }, [user]);

  const updateProfilePhoto = useCallback((url: string) => {
    localStorage.setItem("profilePhotoUrl", url);
    setUser(prev => prev ? { ...prev, profilePhotoUrl: url } : null);
  }, []);

  const updateUser = useCallback((patch: Partial<AuthUser>) => {
    setUser(prev => prev ? { ...prev, ...patch } : null);
  }, []);

  return (
    <AuthContext.Provider value={{ user, token, login, register, logout, updateProfilePhoto, updateUser, isLoading }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextType {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error("useAuth must be used within an AuthProvider");
  }
  return context;
}
