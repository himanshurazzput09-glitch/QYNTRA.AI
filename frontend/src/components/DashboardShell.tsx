"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useAuth, useTheme } from "@/context/Providers";
import { ConfirmDialog, LoadingSkeleton } from "@/components/UIHelpers";
import { QyntraLogo } from "@/components/QyntraLogo";
import {
  LayoutDashboard,
  User,
  Brain,
  Code2,
  GraduationCap,
  MessageCircleHeart,
  MessagesSquare,
  MessageSquareCode,
  Compass,
  BookOpen,
  BarChart3,
  Award,
  Briefcase,
  Bell,
  Settings,
  Shield,
  LogOut,
  Menu,
  X,
  Sun,
  Moon,
  Sparkles,
} from "lucide-react";

const studentNav = [
  { href: "/dashboard", label: "Overview", icon: LayoutDashboard },
  { href: "/dashboard/tutor", label: "AI Tutor", icon: GraduationCap },
  { href: "/dashboard/communication", label: "English Coach", icon: MessageCircleHeart },
  { href: "/dashboard/connect", label: "QYNTRA Connect", icon: MessagesSquare },
  { href: "/dashboard/assessments", label: "Skill Assessment", icon: Brain },
  { href: "/dashboard/coding", label: "Coding Challenges", icon: Code2 },
  { href: "/dashboard/interview", label: "AI Interview", icon: MessageSquareCode },
  { href: "/dashboard/roadmap", label: "Learning Roadmap", icon: Compass },
  { href: "/dashboard/courses", label: "My Courses", icon: BookOpen },
  { href: "/dashboard/internships", label: "Internships", icon: Briefcase },
  { href: "/dashboard/analytics", label: "Progress Analytics", icon: BarChart3 },
  { href: "/dashboard/certificates", label: "Certificates", icon: Award },
  { href: "/dashboard/notifications", label: "Notifications", icon: Bell },
  { href: "/dashboard/profile", label: "My Profile", icon: User },
  { href: "/dashboard/settings", label: "Settings", icon: Settings },
];

export function DashboardShell({ children }: { children: React.ReactNode }) {
  const { user, loading, logout } = useAuth();
  const { theme, toggleTheme } = useTheme();
  const pathname = usePathname();
  const router = useRouter();
  const [mobileOpen, setMobileOpen] = useState(false);
  const [confirmLogout, setConfirmLogout] = useState(false);

  useEffect(() => {
    if (!loading && !user) {
      router.replace("/login");
    }
  }, [loading, user, router]);

  if (loading || !user) {
    return (
      <div className="min-h-screen p-8 max-w-6xl mx-auto">
        <LoadingSkeleton rows={4} />
      </div>
    );
  }

  const navContent = (
    <div className="flex flex-col h-full min-h-0">
      <div className="h-16 px-4 shrink-0 flex items-center justify-between border-b border-[var(--border-color)]">
        <Link href="/" className="flex items-center">
          <QyntraLogo size="sm" showTagline />
        </Link>
        <button onClick={() => setMobileOpen(false)} className="lg:hidden p-1">
          <X className="w-5 h-5" />
        </button>
      </div>

      <nav className="flex-1 overflow-y-auto px-3 py-4 space-y-1">
        {studentNav.map((item) => {
          const active = pathname === item.href;
          return (
            <Link
              key={item.href}
              href={item.href}
              onClick={() => setMobileOpen(false)}
              className={`flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm font-medium transition-all ${
                active
                  ? "bg-gradient-to-r from-[#7C3AED]/20 to-[#06B6D4]/10 text-[var(--text-primary)] border border-[#7C3AED]/40 shadow-sm"
                  : "text-[var(--text-secondary)] hover:bg-[var(--bg-elevated)] hover:text-[var(--text-primary)]"
              }`}
            >
              <item.icon className={`w-4 h-4 shrink-0 ${active ? "text-[#06B6D4]" : ""}`} />
              <span>{item.label}</span>
            </Link>
          );
        })}

        {user.role === "Admin" && (
          <Link
            href="/admin"
            onClick={() => setMobileOpen(false)}
            className={`flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm font-medium transition-all mt-3 ${
              pathname === "/admin"
                ? "bg-[#06B6D4]/20 text-[#06B6D4] border border-[#06B6D4]/40"
                : "text-[#06B6D4] hover:bg-[var(--bg-elevated)]"
            }`}
          >
            <Shield className="w-4 h-4 shrink-0" />
            <span>Admin Console</span>
          </Link>
        )}
      </nav>

      <div className="p-3 shrink-0 border-t border-[var(--border-color)] bg-[var(--bg-secondary)] space-y-2">
        <div className="px-3 py-2 rounded-xl bg-gradient-to-r from-[#7C3AED]/10 to-[#06B6D4]/10 border border-[#7C3AED]/20 flex items-center justify-between">
          <div className="flex items-center gap-2 text-[11px] font-medium">
            <span className="w-2 h-2 rounded-full bg-[#10B981] animate-pulse" />
            <span>Gemini AI Active</span>
          </div>
          <Sparkles className="w-3.5 h-3.5 text-[#06B6D4]" />
        </div>
        <button
          onClick={() => setConfirmLogout(true)}
          className="w-full flex items-center gap-3 px-3 py-2 rounded-xl text-sm font-medium text-red-400 hover:bg-red-500/10 transition-colors"
        >
          <LogOut className="w-4 h-4" />
          <span>Sign Out</span>
        </button>
      </div>
    </div>
  );

  return (
    <div className="min-h-screen flex bg-[var(--bg-primary)]">
      {/* Desktop Sidebar — fixed full height so footer stays pinned at the very bottom */}
      <aside className="hidden lg:flex lg:flex-col fixed inset-y-0 left-0 z-40 w-64 border-r border-[var(--border-color)] bg-[var(--bg-secondary)] h-dvh">
        {navContent}
      </aside>

      {/* Mobile Sidebar */}
      {mobileOpen && (
        <div className="fixed inset-0 z-50 lg:hidden flex">
          <div className="w-64 bg-[var(--bg-secondary)] border-r border-[var(--border-color)] h-dvh">{navContent}</div>
          <div className="flex-1 bg-black/50" onClick={() => setMobileOpen(false)} />
        </div>
      )}

      <div className="flex-1 flex flex-col min-w-0 lg:pl-64">
        <header className="h-16 border-b border-[var(--border-color)] glass-panel px-4 sm:px-6 flex items-center justify-between sticky top-0 z-30">
          <div className="flex items-center gap-3">
            <button onClick={() => setMobileOpen(true)} className="lg:hidden p-2 rounded-xl border border-[var(--border-color)]">
              <Menu className="w-5 h-5" />
            </button>
            <div className="hidden sm:flex items-center gap-2 px-3 py-1 rounded-full bg-[var(--bg-elevated)] border border-[var(--border-color)] text-xs">
              <span className="w-2 h-2 rounded-full bg-[#06B6D4] animate-pulse" />
              <span className="text-[var(--text-secondary)]">AI Workspace:</span>
              <strong className="text-[var(--text-primary)]">{user.fullName}</strong>
            </div>
            <span className="text-[11px] px-2.5 py-0.5 rounded-full bg-gradient-to-r from-[#7C3AED]/20 to-[#06B6D4]/20 border border-[#7C3AED]/30 text-[#06B6D4] font-semibold">
              {user.role}
            </span>
          </div>

          <div className="flex items-center gap-2.5">
            <Link
              href="/dashboard/interview"
              className="hidden md:inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-xs font-semibold shadow-sm hover:opacity-95"
            >
              <Sparkles className="w-3.5 h-3.5" />
              AI Interview
            </Link>
            <button
              onClick={toggleTheme}
              aria-label="Toggle theme"
              className="p-2 rounded-xl border border-[var(--border-color)] hover:bg-[var(--bg-elevated)]"
            >
              {theme === "dark" ? <Sun className="w-4 h-4 text-[#F59E0B]" /> : <Moon className="w-4 h-4 text-[#7C3AED]" />}
            </button>
            <Link href="/dashboard/notifications" className="p-2 rounded-xl border border-[var(--border-color)] hover:bg-[var(--bg-elevated)]">
              <Bell className="w-4 h-4" />
            </Link>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-6 lg:p-8 max-w-7xl w-full mx-auto">{children}</main>
      </div>

      <ConfirmDialog
        open={confirmLogout}
        title="Sign out of QYNTRA AI?"
        message="Your current session will be ended and refresh tokens revoked."
        confirmLabel="Sign Out"
        onCancel={() => setConfirmLogout(false)}
        onConfirm={async () => {
          setConfirmLogout(false);
          await logout();
          router.push("/login");
        }}
      />
    </div>
  );
}
