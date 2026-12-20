"use client";

import React, { useState } from "react";
import Link from "next/link";
import { Check, Crown, Rocket, ShieldCheck, Sparkles, Zap } from "lucide-react";

interface PlanItem {
  id: string;
  name: string;
  tagline: string;
  monthlyPrice: number;
  yearlyPrice: number;
  badge?: string;
  popular?: boolean;
  icon: React.ElementType;
  accent: string;
  cta: string;
  features: string[];
}

const PLANS: PlanItem[] = [
  {
    id: "free",
    name: "Starter",
    tagline: "Perfect for students exploring their technical baseline.",
    monthlyPrice: 0,
    yearlyPrice: 0,
    icon: Zap,
    accent: "text-[#06B6D4] bg-[#06B6D4]/10 border-[#06B6D4]/25",
    cta: "Start Free",
    features: [
      "5 AI Skill Assessments / month",
      "14 IT & Non-IT Skill Categories",
      "Coding Arena (JS, Python, C#)",
      "Basic AI Interview Preview",
      "Personal Progress Dashboard",
    ],
  },
  {
    id: "pro",
    name: "Pro Learner",
    tagline: "Built for job seekers, freshers & active developers.",
    monthlyPrice: 299,
    yearlyPrice: 239,
    badge: "Most Popular",
    popular: true,
    icon: Sparkles,
    accent: "text-white bg-gradient-to-br from-[#7C3AED] to-[#06B6D4] border-transparent",
    cta: "Get Started with Pro",
    features: [
      "Unlimited AI Skill Assessments",
      "Universal AI Video Interview (152+ Roles)",
      "Wrong-Answer Explanation & Feedback",
      "Personalized Learning Roadmaps",
      "QR-Verified Course PDF Certificates",
      "Full AI Performance Analytics",
    ],
  },
  {
    id: "premium",
    name: "Premium Career",
    tagline: "Complete career suite with internships & capstone proof.",
    monthlyPrice: 599,
    yearlyPrice: 479,
    badge: "Best Value",
    icon: Crown,
    accent: "text-[#D4AF37] bg-[#D4AF37]/10 border-[#D4AF37]/30",
    cta: "Go Premium",
    features: [
      "Everything in Pro Learner",
      "3–12 Month Virtual Internships",
      "QR-Verified Internship Certificate",
      "Unlimited AI Coding Problem Generator",
      "Resume & Job Description Interviews",
      "Priority Email & Career Support",
    ],
  },
];

export function PricingSection({ compact = false }: { compact?: boolean }) {
  const [yearly, setYearly] = useState(false);

  return (
    <section className={compact ? "py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8" : "max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-16"}>
      {/* Header */}
      <div className="text-center max-w-2xl mx-auto space-y-4">
        <div className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-semibold bg-[#7C3AED]/10 text-[#7C3AED] border border-[#7C3AED]/25">
          <Rocket className="w-3.5 h-3.5" /> Flexible &amp; Student-Friendly Pricing
        </div>
        <h2 className={compact ? "text-3xl sm:text-4xl font-extrabold tracking-tight" : "text-4xl sm:text-5xl font-extrabold tracking-tight"}>
          Choose Your{" "}
          <span className="bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] bg-clip-text text-transparent">
            Growth Plan
          </span>
        </h2>
        <p className="text-sm sm:text-base text-[var(--text-secondary)]">
          Start free with no credit card required. Upgrade anytime to unlock unlimited AI interviews, internships &amp; verified certificates.
        </p>

        {/* Monthly / Yearly Toggle */}
        <div className="inline-flex items-center p-1 rounded-2xl surface-card border border-[var(--border-color)] mt-2">
          <button
            type="button"
            onClick={() => setYearly(false)}
            className={`px-4 py-2 rounded-xl text-xs font-semibold transition-all ${
              !yearly
                ? "bg-[#7C3AED] text-white shadow-sm"
                : "text-[var(--text-secondary)] hover:text-[var(--text-primary)]"
            }`}
          >
            Monthly
          </button>
          <button
            type="button"
            onClick={() => setYearly(true)}
            className={`px-4 py-2 rounded-xl text-xs font-semibold transition-all flex items-center gap-1.5 ${
              yearly
                ? "bg-[#7C3AED] text-white shadow-sm"
                : "text-[var(--text-secondary)] hover:text-[var(--text-primary)]"
            }`}
          >
            Yearly
            <span
              className={`text-[10px] px-1.5 py-0.5 rounded-full font-bold ${
                yearly ? "bg-white/20 text-white" : "bg-[#10B981]/15 text-[#10B981]"
              }`}
            >
              -20%
            </span>
          </button>
        </div>
      </div>

      {/* Pricing Cards */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6 mt-12 items-stretch">
        {PLANS.map((plan) => {
          const Icon = plan.icon;
          const displayPrice = yearly ? plan.yearlyPrice : plan.monthlyPrice;
          const annualTotal = displayPrice * 12;

          return (
            <div
              key={plan.id}
              className={`relative rounded-3xl flex flex-col transition-all duration-300 ${
                plan.popular
                  ? "p-[2px] bg-gradient-to-b from-[#7C3AED] via-[#6366F1] to-[#06B6D4] shadow-2xl shadow-[#7C3AED]/20 lg:-translate-y-2"
                  : "surface-card border border-[var(--border-color)] hover:border-[#7C3AED]/40 hover:shadow-xl"
              }`}
            >
              {/* Floating Badge */}
              {plan.badge && (
                <div className="absolute -top-3.5 left-1/2 -translate-x-1/2 z-10">
                  <span
                    className={`px-3.5 py-1 rounded-full text-[11px] font-bold tracking-wide uppercase shadow-md ${
                      plan.popular
                        ? "bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white"
                        : "bg-[#0B1B3B] text-[#D4AF37] border border-[#D4AF37]/50"
                    }`}
                  >
                    {plan.badge}
                  </span>
                </div>
              )}

              <div
                className={`h-full rounded-[22px] p-7 flex flex-col ${
                  plan.popular ? "bg-[var(--bg-secondary)]" : ""
                }`}
              >
                {/* Plan Icon & Title */}
                <div className="flex items-start justify-between gap-3">
                  <div>
                    <h3 className="text-xl font-bold">{plan.name}</h3>
                    <p className="text-xs text-[var(--text-secondary)] mt-1 leading-relaxed">
                      {plan.tagline}
                    </p>
                  </div>
                  <div
                    className={`w-11 h-11 rounded-2xl border flex items-center justify-center shrink-0 ${plan.accent}`}
                  >
                    <Icon className="w-5 h-5" />
                  </div>
                </div>

                {/* Price */}
                <div className="mt-6 pb-6 border-b border-[var(--border-color)]">
                  <div className="flex items-baseline gap-1.5">
                    <span className="text-4xl font-extrabold tracking-tight">
                      ₹{displayPrice}
                    </span>
                    <span className="text-sm text-[var(--text-secondary)] font-medium">
                      /month
                    </span>
                  </div>
                  <div className="text-xs text-[var(--text-secondary)] mt-1.5 h-4">
                    {displayPrice === 0
                      ? "Free forever for learners"
                      : yearly
                      ? `Billed ₹${annualTotal.toLocaleString("en-IN")}/year (save 20%)`
                      : "Billed monthly • cancel anytime"}
                  </div>
                </div>

                {/* Features List */}
                <ul className="space-y-3 my-6 flex-1">
                  {plan.features.map((feat) => (
                    <li key={feat} className="flex items-start gap-2.5 text-sm">
                      <span
                        className={`w-5 h-5 rounded-full flex items-center justify-center shrink-0 mt-0.5 ${
                          plan.popular
                            ? "bg-[#7C3AED]/15 text-[#7C3AED]"
                            : "bg-[#10B981]/15 text-[#10B981]"
                        }`}
                      >
                        <Check className="w-3.5 h-3.5 stroke-[2.5]" />
                      </span>
                      <span className="text-[var(--text-primary)] leading-snug">{feat}</span>
                    </li>
                  ))}
                </ul>

                {/* CTA Button */}
                <Link
                  href="/register"
                  className={`w-full text-center py-3 rounded-2xl text-sm font-semibold transition-all ${
                    plan.popular
                      ? "bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] hover:opacity-95 text-white shadow-lg shadow-[#7C3AED]/25"
                      : "bg-[var(--bg-primary)] hover:bg-[var(--bg-elevated)] border border-[var(--border-color)] hover:border-[#7C3AED]/50 text-[var(--text-primary)]"
                  }`}
                >
                  {plan.cta}
                </Link>
              </div>
            </div>
          );
        })}
      </div>

      {/* Bottom Trust Line */}
      <div className="mt-10 flex flex-wrap items-center justify-center gap-x-6 gap-y-2 text-xs text-[var(--text-secondary)]">
        <span className="inline-flex items-center gap-1.5">
          <ShieldCheck className="w-4 h-4 text-[#10B981]" /> Instant QR-Verified Certificates
        </span>
        <span>•</span>
        <span>No credit card needed for Starter</span>
        <span>•</span>
        <span>All 14 IT &amp; Non-IT Categories Included</span>
      </div>
    </section>
  );
}
