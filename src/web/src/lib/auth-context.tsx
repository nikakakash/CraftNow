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
}

interface AuthContextType {
  user: AuthUser | null;
  token: string | null;
  login: (data: LoginRequest) => Promise<void>;
  register: (data: RegisterRequest) => Promise<void>;
  logout: () => void;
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

    // Role could be the string name or the numeric value
    let role: UserRole;
    if (roleStr === "Customer" || roleStr === "1") {
      role = UserRole.Customer;
    } else if (roleStr === "Craftsman" || roleStr === "2") {
      role = UserRole.Craftsman;
    } else {
      role = Number(roleStr) as UserRole;
    }

    return { userId, fullName, role };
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
        setToken(stored);
        setUser(decoded);
      } else {
        // Token expired or invalid
        localStorage.removeItem("token");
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
    setToken(null);
    setUser(null);
  }, []);

  return (
    <AuthContext.Provider value={{ user, token, login, register, logout, isLoading }}>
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
