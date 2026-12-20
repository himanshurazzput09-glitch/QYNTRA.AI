import Link from "next/link";
import { QyntraLogo } from "@/components/QyntraLogo";
import { ArrowUpRight, Mail, ShieldCheck } from "lucide-react";

const platformLinks = [
  { href: "/", label: "Home" },
  { href: "/features", label: "Features" },
  { href: "/how-it-works", label: "How It Works" },
  { href: "/learning-paths", label: "Learning Paths" },
];

const careerLinks = [
  { href: "/register", label: "Skill Assessments" },
  { href: "/register", label: "AI Video Interviews" },
  { href: "/register", label: "Coding Arena" },
  { href: "/register", label: "Virtual Internships" },
];

const companyLinks = [
  { href: "/about", label: "About Us" },
  { href: "/contact", label: "Contact Us" },
  { href: "/verify-certificate", label: "Verify Certificate" },
  { href: "/login", label: "Sign In" },
];

export function Footer() {
  return (
    <footer className="relative mt-auto bg-[var(--bg-secondary)] border-t border-[var(--border-color)] overflow-hidden">
      {/* Subtle top accent hairline matching Navbar */}
      <div className="h-[2px] w-full bg-gradient-to-r from-transparent via-[#7C3AED] to-[#06B6D4] opacity-75" />

      {/* Subtle ambient glow */}
      <div className="absolute inset-0 pointer-events-none bg-[radial-gradient(ellipse_at_bottom_left,_rgba(124,58,237,0.08),transparent_55%),radial-gradient(ellipse_at_top_right,_rgba(6,182,212,0.07),transparent_55%)]" />

      <div className="relative max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 pt-14 pb-10">
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-12 gap-10">
          {/* Brand Column */}
          <div className="lg:col-span-5 space-y-4">
            <QyntraLogo size="md" showTagline />
            <p className="text-sm text-[var(--text-secondary)] leading-relaxed max-w-sm">
              AI-powered skill assessments, universal mock interviews, milestone-based virtual internships, and QR-verified credentials across 14 IT &amp; Non-IT domains.
            </p>
            <div className="flex flex-wrap items-center gap-3 pt-1">
              <a
                href="mailto:qyntraa@gmail.com"
                className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-[var(--bg-elevated)] border border-[var(--border-color)] text-xs font-medium text-[var(--text-secondary)] hover:text-[var(--text-primary)] hover:border-[#06B6D4]/50 transition-colors"
              >
                <Mail className="w-3.5 h-3.5 text-[#06B6D4]" />
                qyntraa@gmail.com
              </a>
              <Link
                href="/verify-certificate"
                className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-[#10B981]/10 border border-[#10B981]/25 text-xs font-semibold text-[#10B981] hover:bg-[#10B981]/15 transition-colors"
              >
                <ShieldCheck className="w-3.5 h-3.5" />
                QR Verified
              </Link>
            </div>
          </div>

          {/* Link Columns */}
          <div className="lg:col-span-2">
            <h4 className="font-semibold text-xs uppercase tracking-wider text-[var(--text-primary)] mb-4">
              Platform
            </h4>
            <ul className="space-y-2.5 text-sm text-[var(--text-secondary)]">
              {platformLinks.map((l) => (
                <li key={l.label}>
                  <Link href={l.href} className="hover:text-[#06B6D4] transition-colors">
                    {l.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          <div className="lg:col-span-3">
            <h4 className="font-semibold text-xs uppercase tracking-wider text-[var(--text-primary)] mb-4">
              Career Suite
            </h4>
            <ul className="space-y-2.5 text-sm text-[var(--text-secondary)]">
              {careerLinks.map((l) => (
                <li key={l.label}>
                  <Link href={l.href} className="inline-flex items-center gap-1 hover:text-[#06B6D4] transition-colors">
                    {l.label}
                    <ArrowUpRight className="w-3 h-3 opacity-50" />
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          <div className="lg:col-span-2">
            <h4 className="font-semibold text-xs uppercase tracking-wider text-[var(--text-primary)] mb-4">
              Company
            </h4>
            <ul className="space-y-2.5 text-sm text-[var(--text-secondary)]">
              {companyLinks.map((l) => (
                <li key={l.label}>
                  <Link href={l.href} className="hover:text-[#06B6D4] transition-colors">
                    {l.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        </div>

        {/* Bottom Legal Bar */}
        <div className="mt-12 pt-6 border-t border-[var(--border-color)] flex flex-col sm:flex-row items-center justify-between gap-3 text-xs text-[var(--text-secondary)]">
          <span>© 2026 QYNTRA AI. All rights reserved.</span>
          <div className="flex items-center gap-5">
            <Link href="/privacy" className="hover:text-[var(--text-primary)] transition-colors">
              Privacy Policy
            </Link>
            <Link href="/terms" className="hover:text-[var(--text-primary)] transition-colors">
              Terms of Service
            </Link>
            <Link href="/verify-certificate" className="hover:text-[var(--text-primary)] transition-colors">
              Credential Check
            </Link>
          </div>
        </div>
      </div>
    </footer>
  );
}
