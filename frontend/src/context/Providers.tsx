"use client";

import React, { createContext, useContext, useEffect, useState } from "react";
import { apiFetch, clearTokens, setTokens } from "@/lib/api";
import { CheckCircle2, AlertTriangle, Info, XCircle, X } from "lucide-react";

export interface UserProfile {
  bio?: string;
  avatarUrl?: string;
  location?: string;
  currentRole?: string;
  targetRole?: string;
  experienceLevel?: string;
  githubUrl?: string;
  linkedInUrl?: string;
  dailyLearningMinutes: number;
  learningStreak: number;
  totalLearningMinutes: number;
}

export interface User {
  id: string;
  fullName: string;
  email: string;
  role: "Student" | "Instructor" | "Admin";
  emailConfirmed: boolean;
  isActive: boolean;
  profile?: UserProfile;
}

interface LoginResult {
  user?: User;
  requiresOtp?: boolean;
  email?: string;
  otpMessage?: string;
  devOtpPreview?: string;
}

interface AuthContextValue {
  user: User | null;
  loading: boolean;
  login: (email: string, password: string) => Promise<LoginResult>;
  verifyAdminOtp: (email: string, code: string) => Promise<User>;
  verifyRegisterOtp: (email: string, code: string) => Promise<User>;
  resendOtp: (email: string) => Promise<LoginResult>;
  register: (fullName: string, email: string, password: string, role?: string) => Promise<LoginResult>;
  logout: () => Promise<void>;
  refreshUser: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

interface ThemeContextValue {
  theme: "dark" | "light";
  toggleTheme: () => void;
}

const ThemeContext = createContext<ThemeContextValue>({ theme: "dark", toggleTheme: () => {} });

type ToastType = "success" | "error" | "info" | "warning";
interface ToastItem {
  id: string;
  type: ToastType;
  message: string;
}

const ToastContext = createContext<{ showToast: (message: string, type?: ToastType) => void }>({
  showToast: () => {},
});

export function Providers({ children }: { children: React.ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);
  const [theme, setTheme] = useState<"dark" | "light">("dark");
  const [toasts, setToasts] = useState<ToastItem[]>([]);

  useEffect(() => {
    const savedTheme = (localStorage.getItem("qyntra_theme") as "dark" | "light") || "dark";
    setTheme(savedTheme);
    document.documentElement.classList.toggle("dark", savedTheme === "dark");

    const savedUser = localStorage.getItem("qyntra_user");
    const token = localStorage.getItem("qyntra_access_token");
    if (savedUser && token) {
      try {
        setUser(JSON.parse(savedUser));
      } catch {
        clearTokens();
      }
      apiFetch<User>("/api/users/profile")
        .then((u) => {
          setUser(u);
          localStorage.setItem("qyntra_user", JSON.stringify(u));
        })
        .catch(() => {
          clearTokens();
          setUser(null);
        })
        .finally(() => setLoading(false));
    } else {
      setLoading(false);
    }
  }, []);

  const toggleTheme = () => {
    const next = theme === "dark" ? "light" : "dark";
    setTheme(next);
    localStorage.setItem("qyntra_theme", next);
    document.documentElement.classList.toggle("dark", next === "dark");
  };

  const showToast = (message: string, type: ToastType = "info") => {
    const id = Math.random().toString(36).slice(2);
    setToasts((prev) => [...prev, { id, type, message }]);
    setTimeout(() => {
      setToasts((prev) => prev.filter((t) => t.id !== id));
    }, 4200);
  };

  const login = async (email: string, password: string): Promise<LoginResult> => {
    const data = await apiFetch<{
      accessToken: string;
      refreshToken: string;
      user: User;
      requiresOtp?: boolean;
      otpMessage?: string;
      devOtpPreview?: string;
    }>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password }),
    });
    if (data.requiresOtp) {
      return {
        requiresOtp: true,
        email: data.user.email,
        otpMessage: data.otpMessage,
        devOtpPreview: data.devOtpPreview,
      };
    }
    setTokens(data.accessToken, data.refreshToken);
    localStorage.setItem("qyntra_user", JSON.stringify(data.user));
    setUser(data.user);
    return { user: data.user };
  };

  const verifyAdminOtp = async (email: string, code: string) => {
    const data = await apiFetch<{ accessToken: string; refreshToken: string; user: User }>("/api/auth/verify-admin-otp", {
      method: "POST",
      body: JSON.stringify({ email, code }),
    });
    setTokens(data.accessToken, data.refreshToken);
    localStorage.setItem("qyntra_user", JSON.stringify(data.user));
    setUser(data.user);
    return data.user;
  };

  const verifyRegisterOtp = async (email: string, code: string) => {
    const data = await apiFetch<{ accessToken: string; refreshToken: string; user: User }>("/api/auth/verify-register-otp", {
      method: "POST",
      body: JSON.stringify({ email, code }),
    });
    setTokens(data.accessToken, data.refreshToken);
    localStorage.setItem("qyntra_user", JSON.stringify(data.user));
    setUser(data.user);
    return data.user;
  };

  const resendOtp = async (email: string): Promise<LoginResult> => {
    const data = await apiFetch<{
      user: User;
      requiresOtp?: boolean;
      otpMessage?: string;
      devOtpPreview?: string;
    }>("/api/auth/resend-otp", {
      method: "POST",
      body: JSON.stringify({ email }),
    });
    return {
      requiresOtp: true,
      email: data.user.email,
      otpMessage: data.otpMessage,
      devOtpPreview: data.devOtpPreview,
    };
  };

  const register = async (fullName: string, email: string, password: string, role = "Student"): Promise<LoginResult> => {
    const data = await apiFetch<{
      accessToken: string;
      refreshToken: string;
      user: User;
      requiresOtp?: boolean;
      otpMessage?: string;
      devOtpPreview?: string;
    }>("/api/auth/register", {
      method: "POST",
      body: JSON.stringify({ fullName, email, password, role }),
    });
    if (data.requiresOtp) {
      return {
        requiresOtp: true,
        email: data.user.email,
        otpMessage: data.otpMessage,
        devOtpPreview: data.devOtpPreview,
      };
    }
    setTokens(data.accessToken, data.refreshToken);
    localStorage.setItem("qyntra_user", JSON.stringify(data.user));
    setUser(data.user);
    return { user: data.user };
  };

  const logout = async () => {
    try {
      const refreshToken = localStorage.getItem("qyntra_refresh_token");
      await apiFetch("/api/auth/logout", {
        method: "POST",
        body: JSON.stringify({ refreshToken }),
      });
    } catch {
      // ignore
    } finally {
      clearTokens();
      setUser(null);
    }
  };

  const refreshUser = async () => {
    const u = await apiFetch<User>("/api/users/profile");
    setUser(u);
    localStorage.setItem("qyntra_user", JSON.stringify(u));
  };

  return (
    <ThemeContext.Provider value={{ theme, toggleTheme }}>
      <ToastContext.Provider value={{ showToast }}>
        <AuthContext.Provider value={{ user, loading, login, verifyAdminOtp, verifyRegisterOtp, resendOtp, register, logout, refreshUser }}>
          {children}
          <div className="fixed bottom-4 right-4 z-50 flex flex-col gap-2 max-w-sm w-full pointer-events-none px-4 sm:px-0">
            {toasts.map((t) => (
              <div
                key={t.id}
                className="pointer-events-auto surface-card rounded-xl px-4 py-3 shadow-xl flex items-center gap-3 text-sm animate-in fade-in slide-in-from-bottom-2"
              >
                {t.type === "success" && <CheckCircle2 className="w-5 h-5 text-[#10B981] shrink-0" />}
                {t.type === "error" && <XCircle className="w-5 h-5 text-red-500 shrink-0" />}
                {t.type === "warning" && <AlertTriangle className="w-5 h-5 text-[#F59E0B] shrink-0" />}
                {t.type === "info" && <Info className="w-5 h-5 text-[#06B6D4] shrink-0" />}
                <span className="flex-1">{t.message}</span>
                <button
                  onClick={() => setToasts((prev) => prev.filter((x) => x.id !== t.id))}
                  className="opacity-60 hover:opacity-100"
                >
                  <X className="w-4 h-4" />
                </button>
              </div>
            ))}
          </div>
        </AuthContext.Provider>
      </ToastContext.Provider>
    </ThemeContext.Provider>
  );
}

export const useAuth = () => {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within Providers");
  return ctx;
};
export const useTheme = () => useContext(ThemeContext);
export const useToast = () => useContext(ToastContext);
