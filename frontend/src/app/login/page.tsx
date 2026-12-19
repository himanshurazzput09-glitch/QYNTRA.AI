"use client";

import React, { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useAuth, useToast } from "@/context/Providers";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { QyntraLogo } from "@/components/QyntraLogo";
import { KeyRound, Lock, Mail, ShieldCheck } from "lucide-react";

const loginSchema = z.object({
  email: z.string().email("Enter a valid email address"),
  password: z.string().min(6, "Password must be at least 6 characters"),
});

type LoginForm = z.infer<typeof loginSchema>;

export default function LoginPage() {
  const { login, verifyAdminOtp } = useAuth();
  const { showToast } = useToast();
  const router = useRouter();
  const [submitting, setSubmitting] = useState(false);

  // Admin 2FA Email OTP state
  const [otpStep, setOtpStep] = useState<{
    email: string;
    message?: string;
    devPreview?: string;
  } | null>(null);
  const [otpCode, setOtpCode] = useState("");

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<LoginForm>({ resolver: zodResolver(loginSchema) });

  const onSubmit = async (values: LoginForm) => {
    setSubmitting(true);
    try {
      const res = await login(values.email, values.password);
      if (res.requiresOtp && res.email) {
        setOtpStep({
          email: res.email,
          message: res.otpMessage,
          devPreview: res.devOtpPreview,
        });
        showToast("Admin verification code required. Check your email.", "info");
        return;
      }
      if (res.user) {
        showToast(`Welcome back, ${res.user.fullName}!`, "success");
        router.push(res.user.role === "Admin" ? "/admin" : "/dashboard");
      }
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Login failed", "error");
    } finally {
      setSubmitting(false);
    }
  };

  const handleVerifyOtp = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!otpStep) return;
    setSubmitting(true);
    try {
      const user = await verifyAdminOtp(otpStep.email, otpCode);
      showToast(`Admin verified! Welcome, ${user.fullName}.`, "success");
      router.push("/admin");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Invalid verification code", "error");
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 flex items-center justify-center px-4 py-14">
        <div className="surface-card rounded-2xl max-w-md w-full p-8 space-y-6 shadow-2xl">
          <div className="text-center space-y-3">
            {otpStep ? (
              <div className="w-11 h-11 rounded-xl bg-gradient-to-br from-[#7C3AED] to-[#06B6D4] text-white flex items-center justify-center mx-auto">
                <ShieldCheck className="w-5 h-5" />
              </div>
            ) : (
              <div className="flex justify-center">
                <QyntraLogo size="md" showTagline />
              </div>
            )}
            <h1 className="text-2xl font-bold">{otpStep ? "Verify Admin Email Code" : "Sign in to QYNTRA AI"}</h1>
            <p className="text-sm text-[var(--text-secondary)]">
              {otpStep
                ? `Enter the 6-digit security code sent to ${otpStep.email}.`
                : "Continue your skill assessments and personalized roadmap."}
            </p>
          </div>

          {otpStep ? (
            <form onSubmit={handleVerifyOtp} className="space-y-4">
              {otpStep.message && (
                <div className="p-3 rounded-xl bg-[#06B6D4]/10 border border-[#06B6D4]/30 text-xs text-[#06B6D4]">
                  {otpStep.message}
                  {otpStep.devPreview && (
                    <div className="mt-1.5 font-mono font-bold text-sm text-[var(--text-primary)]">
                      Dev Code: {otpStep.devPreview}
                    </div>
                  )}
                </div>
              )}

              <div>
                <label className="block text-xs font-medium mb-1.5">6-Digit Verification Code</label>
                <div className="relative">
                  <KeyRound className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-3" />
                  <input
                    required
                    maxLength={6}
                    value={otpCode}
                    onChange={(e) => setOtpCode(e.target.value)}
                    placeholder="123456"
                    className="w-full pl-9 pr-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm tracking-widest font-mono focus:outline-none focus:border-[#7C3AED]"
                  />
                </div>
              </div>

              <button
                type="submit"
                disabled={submitting || otpCode.trim().length < 6}
                className="w-full py-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] disabled:opacity-60 text-white font-semibold text-sm transition-colors"
              >
                {submitting ? "Verifying..." : "Verify & Open Admin Console"}
              </button>

              <button
                type="button"
                onClick={() => {
                  setOtpStep(null);
                  setOtpCode("");
                }}
                className="w-full text-xs text-[var(--text-secondary)] hover:underline"
              >
                Back to Sign In
              </button>
            </form>
          ) : (
            <>
              <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
                <div>
                  <label className="block text-xs font-medium mb-1.5">Email Address</label>
                  <div className="relative">
                    <Mail className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-3" />
                    <input
                      {...register("email")}
                      type="email"
                      placeholder="you@example.com"
                      className="w-full pl-9 pr-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                    />
                  </div>
                  {errors.email && <p className="text-xs text-red-400 mt-1">{errors.email.message}</p>}
                </div>

                <div>
                  <div className="flex justify-between items-center mb-1.5">
                    <label className="text-xs font-medium">Password</label>
                    <Link href="/forgot-password" className="text-xs text-[#06B6D4] hover:underline">
                      Forgot password?
                    </Link>
                  </div>
                  <div className="relative">
                    <Lock className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-3" />
                    <input
                      {...register("password")}
                      type="password"
                      placeholder="••••••••"
                      className="w-full pl-9 pr-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                    />
                  </div>
                  {errors.password && <p className="text-xs text-red-400 mt-1">{errors.password.message}</p>}
                </div>

                <button
                  type="submit"
                  disabled={submitting}
                  className="w-full py-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] disabled:opacity-60 text-white font-semibold text-sm transition-colors"
                >
                  {submitting ? "Signing in..." : "Sign In"}
                </button>
              </form>

              <p className="text-center text-xs text-[var(--text-secondary)]">
                Don’t have an account?{" "}
                <Link href="/register" className="text-[#06B6D4] font-medium hover:underline">
                  Create one free
                </Link>
              </p>
            </>
          )}
        </div>
      </main>
      <Footer />
    </div>
  );
}
