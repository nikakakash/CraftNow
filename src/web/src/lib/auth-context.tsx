"use client";

import {
  createContext,
  useContext,
  useState,
  useEffect,
  useCallback,
  type ReactNode,
} from "react";
import { api } from "./api";
import { UserRole } from "./types";
import type { LoginRequest, RegisterRequest } from "./types";

export interface AuthUser {
  userId: string;
  fullName: string;
  role: UserRole;
  isAdmin: boolean;
  profilePhotoUrl?: string;
}

interface AuthContextType {
  user: AuthUser | null;
  token: string | null;
  login: (data: LoginRequest) => Promise<void>;
  register: (data: RegisterRequest) => Promise<void>;
  logout: () => void;
  updateProfilePhoto: (url: string) => void;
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

    return { userId, fullName, role, isAdmin };
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [token, setToken] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    const stored = localStorage.getItem("token");
    if (stored) {
      const decoded = decodeToken(stored);
      if (decoded) {
        const savedPhoto = localStorage.getItem("profilePhotoUrl");
        if (savedPhoto) decoded.profilePhotoUrl = savedPhoto;
        setToken(stored);
        setUser(decoded);
      } else {
        localStorage.removeItem("token");
        localStorage.removeItem("profilePhotoUrl");
      }
    }
    setIsLoading(false);
  }, []);

  const login = useCallback(async (data: LoginRequest) => {
    const res = await api.auth.login(data);
    localStorage.setItem("token", res.token);
    setToken(res.token);
    const decoded = decodeToken(res.token);
    setUser(decoded);
  }, []);

  const register = useCallback(async (data: RegisterRequest) => {
    const res = await api.auth.register(data);
    localStorage.setItem("token", res.token);
    setToken(res.token);
    const decoded = decodeToken(res.token);
    setUser(decoded);
  }, []);

  const logout = useCallback(() => {
    localStorage.removeItem("token");
    localStorage.removeItem("profilePhotoUrl");
    setToken(null);
    setUser(null);
  }, []);

  const updateProfilePhoto = useCallback((url: string) => {
    localStorage.setItem("profilePhotoUrl", url);
    setUser(prev => prev ? { ...prev, profilePhotoUrl: url } : null);
  }, []);

  return (
    <AuthContext.Provider value={{ user, token, login, register, logout, updateProfilePhoto, isLoading }}>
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
