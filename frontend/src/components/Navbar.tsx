"use client";

import React, { useState } from "react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useAuth, useTheme } from "@/context/Providers";
import { QyntraLogo } from "@/components/QyntraLogo";
import { Menu, X, Sun, Moon, LayoutDashboard, ArrowRight, LogOut, Sparkles } from "lucide-react";

const navLinks = [
  { href: "/features", label: "Features" },
  { href: "/how-it-works", label: "How It Works" },
  { href: "/learning-paths", label: "Paths" },
  { href: "/pricing", label: "Pricing" },
  { href: "/about", label: "About" },
  { href: "/contact", label: "Contact" },
];

export function Navbar() {
  const pathname = usePathname();
  const { user, logout } = useAuth();
  const { theme, toggleTheme } = useTheme();
  const [open, setOpen] = useState(false);

  return (
    <header className="sticky top-0 z-40 glass-panel border-b border-[var(--border-color)]">
      {/* Subtle AI gradient top hairline */}
      <div className="h-[2px] w-full bg-gradient-to-r from-transparent via-[#7C3AED] to-[#06B6D4] opacity-80" />

      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between gap-4">
        {/* Brand */}
        <Link href="/" className="flex items-center shrink-0 hover:opacity-95 transition-opacity">
          <QyntraLogo size="sm" showTagline />
        </Link>

        {/* Centered Pill Navigation */}
        <nav className="hidden lg:flex items-center gap-1 p-1 rounded-full bg-[var(--bg-elevated)]/80 border border-[var(--border-color)] text-xs font-medium whitespace-nowrap">
          {navLinks.map((l) => {
            const active = pathname === l.href;
            return (
              <Link
                key={l.href}
                href={l.href}
                className={`px-3.5 py-1.5 rounded-full transition-all ${
                  active
                    ? "bg-gradient-to-r from-[#7C3AED] to-[#6D28D9] text-white shadow-sm"
                    : "text-[var(--text-secondary)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-secondary)]/60"
                }`}
              >
                {l.label}
              </Link>
            );
          })}
        </nav>

        {/* Right Actions */}
        <div className="hidden lg:flex items-center gap-2.5 shrink-0">
          <button
            onClick={toggleTheme}
            aria-label="Toggle theme"
            className="p-2 rounded-xl border border-[var(--border-color)] hover:border-[#06B6D4]/40 hover:bg-[var(--bg-elevated)] transition-colors"
          >
            {theme === "dark" ? <Sun className="w-4 h-4 text-[#F59E0B]" /> : <Moon className="w-4 h-4 text-[#7C3AED]" />}
          </button>

          {user ? (
            <div className="flex items-center gap-2">
              <Link
                href={user.role === "Admin" ? "/admin" : "/dashboard"}
                className="inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] hover:opacity-95 text-white text-xs font-semibold shadow-md shadow-[#7C3AED]/25 transition-all"
              >
                <LayoutDashboard className="w-3.5 h-3.5" />
                {user.role === "Admin" ? "Admin Console" : "AI Workspace"}
              </Link>
              <button
                onClick={logout}
                title="Sign Out"
                className="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl border border-[var(--border-color)] hover:border-red-400/50 text-xs font-semibold text-red-400 transition-colors"
              >
                <LogOut className="w-3.5 h-3.5" />
                Sign Out
              </button>
            </div>
          ) : (
            <>
              <Link
                href="/login"
                className="px-3.5 py-2 rounded-xl text-xs font-semibold text-[var(--text-secondary)] hover:text-[var(--text-primary)] hover:bg-[var(--bg-elevated)] transition-colors"
              >
                Sign In
              </Link>
              <Link
                href="/register"
                className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] hover:opacity-95 text-white text-xs font-semibold shadow-md shadow-[#7C3AED]/25 transition-all"
              >
                Start Free
                <ArrowRight className="w-3.5 h-3.5" />
              </Link>
            </>
          )}
        </div>

        {/* Mobile Controls */}
        <div className="flex lg:hidden items-center gap-2">
          <button onClick={toggleTheme} aria-label="Toggle theme" className="p-2 rounded-xl border border-[var(--border-color)]">
            {theme === "dark" ? <Sun className="w-4 h-4 text-[#F59E0B]" /> : <Moon className="w-4 h-4 text-[#7C3AED]" />}
          </button>
          <button onClick={() => setOpen(!open)} aria-label="Toggle menu" className="p-2 rounded-xl border border-[var(--border-color)]">
            {open ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
          </button>
        </div>
      </div>

      {/* Mobile Menu */}
      {open && (
        <div className="lg:hidden border-t border-[var(--border-color)] bg-[var(--bg-secondary)] px-4 py-4 space-y-2">
          {navLinks.map((l) => (
            <Link
              key={l.href}
              href={l.href}
              onClick={() => setOpen(false)}
              className={`block px-3 py-2 rounded-xl text-sm font-medium ${
                pathname === l.href ? "bg-[#7C3AED]/15 text-[#7C3AED]" : "text-[var(--text-secondary)] hover:text-[#06B6D4]"
              }`}
            >
              {l.label}
            </Link>
          ))}
          <div className="pt-3 border-t border-[var(--border-color)] space-y-2.5">
            {user ? (
              <>
                <Link
                  href={user.role === "Admin" ? "/admin" : "/dashboard"}
                  onClick={() => setOpen(false)}
                  className="w-full inline-flex items-center justify-center gap-2 py-2.5 px-4 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-sm font-semibold shadow-md shadow-[#7C3AED]/25 border border-white/15"
                >
                  <span className="w-5 h-5 rounded-md bg-white/20 flex items-center justify-center">
                    <Sparkles className="w-3.5 h-3.5" />
                  </span>
                  <span>{user.role === "Admin" ? "Admin Console" : "AI Workspace"}</span>
                </Link>
                <div className="grid grid-cols-2 gap-2">
                  <Link
                    href="/login"
                    onClick={() => setOpen(false)}
                    className="text-center py-2 rounded-xl border border-[var(--border-color)] text-xs font-semibold hover:bg-[var(--bg-elevated)]"
                  >
                    Login / Switch
                  </Link>
                  <button
                    onClick={() => {
                      setOpen(false);
                      logout();
                    }}
                    className="inline-flex items-center justify-center gap-1.5 py-2 rounded-xl border border-red-500/30 text-red-400 text-xs font-semibold hover:bg-red-500/10"
                  >
                    <LogOut className="w-3.5 h-3.5" /> Sign Out
                  </button>
                </div>
              </>
            ) : (
              <div className="flex gap-2">
                <Link href="/login" onClick={() => setOpen(false)} className="flex-1 text-center py-2.5 rounded-xl border border-[var(--border-color)] text-sm font-medium">
                  Sign In
                </Link>
                <Link href="/register" onClick={() => setOpen(false)} className="flex-1 text-center py-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-sm font-semibold">
                  Register
                </Link>
              </div>
            )}
          </div>
        </div>
      )}
    </header>
  );
}
