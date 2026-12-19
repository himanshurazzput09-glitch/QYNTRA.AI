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
import { Lock, Mail, User as UserIcon } from "lucide-react";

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
  const { register: registerUser } = useAuth();
  const { showToast } = useToast();
  const router = useRouter();
  const [submitting, setSubmitting] = useState(false);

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
      await registerUser(values.fullName, values.email, values.password, values.role);
      showToast("Account created! Welcome to QYNTRA AI.", "success");
      router.push("/dashboard");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Registration failed", "error");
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
            <div className="flex justify-center">
              <QyntraLogo size="md" showTagline />
            </div>
            <h1 className="text-2xl font-bold">Create Your Account</h1>
            <p className="text-sm text-[var(--text-secondary)]">Start assessing your technical skills in seconds.</p>
          </div>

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
                  placeholder="you@example.com"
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
              {submitting ? "Creating Account..." : "Create Free Account"}
            </button>
          </form>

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
