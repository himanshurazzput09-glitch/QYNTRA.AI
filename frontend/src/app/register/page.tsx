"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { useAuth, useToast } from "@/context/Providers";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { QyntraLogo } from "@/components/QyntraLogo";
import { ArrowLeft, Lock, Mail, RefreshCw, ShieldCheck, User as UserIcon } from "lucide-react";

const registerSchema = z.object({
  fullName: z.string().min(2, "Full name must be at least 2 characters"),
  email: z.string().email("Enter a valid email address"),
  password: z
    .string()
    .min(8, "Minimum 8 characters")
    .regex(/[A-Z]/, "Include at least one uppercase letter")
    .regex(/[0-9]/, "Include at least one number"),
  role: z.enum(["Student", "Instructor"]),
});

type RegisterForm = z.infer<typeof registerSchema>;

export default function RegisterPage() {
  const { register: registerUser, verifyRegisterOtp, resendOtp } = useAuth();
  const { showToast } = useToast();
  const router = useRouter();
  const [submitting, setSubmitting] = useState(false);

  // OTP Verification Step
  const [otpEmail, setOtpEmail] = useState<string | null>(null);
  const [otpMessage, setOtpMessage] = useState<string>("");
  const [devOtpPreview, setDevOtpPreview] = useState<string | null>(null);
  const [otpCode, setOtpCode] = useState("");
  const [verifying, setVerifying] = useState(false);
  const [resending, setResending] = useState(false);
  const [cooldown, setCooldown] = useState(0);

  useEffect(() => {
    if (cooldown <= 0) return;
    const t = setTimeout(() => setCooldown((c) => c - 1), 1000);
    return () => clearTimeout(t);
  }, [cooldown]);

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<RegisterForm>({
    resolver: zodResolver(registerSchema),
    defaultValues: { role: "Student" },
  });

  const onSubmit = async (values: RegisterForm) => {
    setSubmitting(true);
    try {
      const res = await registerUser(values.fullName, values.email, values.password, values.role);
      if (res.requiresOtp && res.email) {
        setOtpEmail(res.email);
        setOtpMessage(res.otpMessage || `We sent a 6-digit code to ${res.email}.`);
        setDevOtpPreview(res.devOtpPreview || null);
        setCooldown(30);
        showToast("Verification code sent to your email!", "success");
      } else {
        showToast("Account created! Welcome to QYNTRA AI.", "success");
        router.push("/dashboard");
      }
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Registration failed", "error");
    } finally {
      setSubmitting(false);
    }
  };

  const handleVerifyOtp = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!otpEmail || otpCode.trim().length !== 6) {
      showToast("Enter the 6-digit code from your email.", "warning");
      return;
    }
    setVerifying(true);
    try {
      await verifyRegisterOtp(otpEmail, otpCode.trim());
      showToast("Email verified! Welcome to QYNTRA AI.", "success");
      router.push("/dashboard");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Invalid or expired code", "error");
    } finally {
      setVerifying(false);
    }
  };

  const handleResend = async () => {
    if (!otpEmail || cooldown > 0) return;
    setResending(true);
    try {
      const res = await resendOtp(otpEmail);
      setOtpMessage(res.otpMessage || `A new code was sent to ${otpEmail}.`);
      setDevOtpPreview(res.devOtpPreview || null);
      setCooldown(30);
      showToast("New verification code sent!", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to resend code", "error");
    } finally {
      setResending(false);
    }
  };

  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 flex items-center justify-center px-4 py-14">
        <div className="surface-card rounded-2xl max-w-md w-full p-8 space-y-6 shadow-2xl">
          <div className="text-center space-y-3">
            <div className="flex justify-center">
              <QyntraLogo size="md" showTagline />
            </div>
            {otpEmail ? (
              <>
                <div className="w-12 h-12 mx-auto rounded-2xl bg-[#7C3AED]/15 text-[#7C3AED] flex items-center justify-center">
                  <ShieldCheck className="w-6 h-6" />
                </div>
                <h1 className="text-2xl font-bold">Verify Your Email</h1>
                <p className="text-sm text-[var(--text-secondary)]">{otpMessage}</p>
              </>
            ) : (
              <>
                <h1 className="text-2xl font-bold">Create Your Account</h1>
                <p className="text-sm text-[var(--text-secondary)]">We&apos;ll send a 6-digit OTP to verify your email.</p>
              </>
            )}
          </div>

          {otpEmail ? (
            <form onSubmit={handleVerifyOtp} className="space-y-4">
              {devOtpPreview && (
                <div className="p-3 rounded-xl bg-amber-500/10 border border-amber-500/30 text-xs text-center text-amber-400">
                  Local Dev OTP Preview: <strong className="font-mono text-sm tracking-widest">{devOtpPreview}</strong>
                </div>
              )}

              <div>
                <label className="block text-xs font-medium mb-1.5 text-center">Enter 6-Digit Verification Code</label>
                <input
                  value={otpCode}
                  onChange={(e) => setOtpCode(e.target.value.replace(/\D/g, "").slice(0, 6))}
                  placeholder="000000"
                  inputMode="numeric"
                  maxLength={6}
                  autoFocus
                  className="w-full px-4 py-3 text-center text-2xl font-mono font-bold tracking-[0.5em] rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] focus:outline-none focus:border-[#7C3AED]"
                />
              </div>

              <button
                type="submit"
                disabled={verifying || otpCode.length !== 6}
                className="w-full py-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] disabled:opacity-60 text-white font-semibold text-sm transition-colors"
              >
                {verifying ? "Verifying..." : "Verify & Open Workspace"}
              </button>

              <div className="flex items-center justify-between text-xs pt-1">
                <button
                  type="button"
                  onClick={() => {
                    setOtpEmail(null);
                    setOtpCode("");
                    setDevOtpPreview(null);
                  }}
                  className="inline-flex items-center gap-1 text-[var(--text-secondary)] hover:text-[var(--text-primary)]"
                >
                  <ArrowLeft className="w-3.5 h-3.5" /> Back
                </button>
                <button
                  type="button"
                  disabled={resending || cooldown > 0}
                  onClick={handleResend}
                  className="inline-flex items-center gap-1 text-[#06B6D4] font-medium disabled:opacity-50"
                >
                  <RefreshCw className={`w-3.5 h-3.5 ${resending ? "animate-spin" : ""}`} />
                  {cooldown > 0 ? `Resend in ${cooldown}s` : "Resend OTP"}
                </button>
              </div>
            </form>
          ) : (
            <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
              <div>
                <label className="block text-xs font-medium mb-1.5">Full Name</label>
                <div className="relative">
                  <UserIcon className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-3" />
                  <input
                    {...register("fullName")}
                    placeholder="Rohan Sharma"
                    className="w-full pl-9 pr-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                  />
                </div>
                {errors.fullName && <p className="text-xs text-red-400 mt-1">{errors.fullName.message}</p>}
              </div>

              <div>
                <label className="block text-xs font-medium mb-1.5">Email Address</label>
                <div className="relative">
                  <Mail className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-3" />
                  <input
                    {...register("email")}
                    type="email"
                    placeholder="you@gmail.com"
                    className="w-full pl-9 pr-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                  />
                </div>
                {errors.email && <p className="text-xs text-red-400 mt-1">{errors.email.message}</p>}
              </div>

              <div>
                <label className="block text-xs font-medium mb-1.5">Password</label>
                <div className="relative">
                  <Lock className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-3" />
                  <input
                    {...register("password")}
                    type="password"
                    placeholder="Min 8 chars, 1 uppercase, 1 number"
                    className="w-full pl-9 pr-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                  />
                </div>
                {errors.password && <p className="text-xs text-red-400 mt-1">{errors.password.message}</p>}
              </div>

              <div>
                <label className="block text-xs font-medium mb-1.5">Account Role</label>
                <select
                  {...register("role")}
                  className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                >
                  <option value="Student">Student / Job Seeker</option>
                  <option value="Instructor">Instructor</option>
                </select>
              </div>

              <button
                type="submit"
                disabled={submitting}
                className="w-full py-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] disabled:opacity-60 text-white font-semibold text-sm transition-colors"
              >
                {submitting ? "Sending OTP..." : "Create Account & Send OTP"}
              </button>
            </form>
          )}

          <p className="text-center text-xs text-[var(--text-secondary)]">
            Already have an account?{" "}
            <Link href="/login" className="text-[#06B6D4] font-medium hover:underline">
              Sign in
            </Link>
          </p>
        </div>
      </main>
      <Footer />
    </div>
  );
}
