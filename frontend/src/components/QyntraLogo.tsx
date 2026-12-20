"use client";

import React from "react";

export function QyntraLogo({
  size = "md",
  showTagline = false,
  inverted = false,
}: {
  size?: "sm" | "md" | "lg";
  showTagline?: boolean;
  inverted?: boolean;
}) {
  const iconSize = size === "lg" ? "w-12 h-12" : size === "sm" ? "w-8 h-8" : "w-10 h-10";
  const textSize = size === "lg" ? "text-2xl" : size === "sm" ? "text-base" : "text-xl";

  return (
    <div className="inline-flex items-center gap-2.5 select-none">
      {/* Vector Q + Graduation Cap + Book + Orbital Swoosh */}
      <svg
        viewBox="0 0 64 64"
        fill="none"
        xmlns="http://www.w3.org/2000/svg"
        className={`${iconSize} shrink-0 drop-shadow-[0_4px_12px_rgba(124,58,237,0.35)]`}
      >
        <defs>
          <linearGradient id="qGrad" x1="10" y1="12" x2="54" y2="56" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stopColor="#8B5CF6" />
            <stop offset="55%" stopColor="#6366F1" />
            <stop offset="100%" stopColor="#06B6D4" />
          </linearGradient>
          <linearGradient id="orbitGrad" x1="6" y1="42" x2="58" y2="24" gradientUnits="userSpaceOnUse">
            <stop offset="0%" stopColor="#38BDF8" />
            <stop offset="100%" stopColor="#22D3EE" />
          </linearGradient>
        </defs>

        {/* Graduation Cap */}
        <path d="M32 6L12 14.5L32 23L52 14.5L32 6Z" fill="#E2E8F0" />
        <path d="M21 18.5V24.5C21 27 26 29 32 29C38 29 43 27 43 24.5V18.5L32 23L21 18.5Z" fill="#CBD5E1" />
        <path d="M15 16V26" stroke="#F59E0B" strokeWidth="2" strokeLinecap="round" />
        <circle cx="15" cy="27.5" r="2.2" fill="#F59E0B" />

        {/* Q Ring */}
        <circle cx="32" cy="37" r="14.5" stroke="url(#qGrad)" strokeWidth="6.5" />
        {/* Q Tail */}
        <path d="M38 44L49 55" stroke="url(#qGrad)" strokeWidth="6.5" strokeLinecap="round" />

        {/* Open Book Inside Q */}
        <path
          d="M24 33.5C26.5 32.5 29.5 33 32 34.8C34.5 33 37.5 32.5 40 33.5V41.5C37.5 40.5 34.5 41 32 42.8C29.5 41 26.5 40.5 24 41.5V33.5Z"
          fill="currentColor"
          className={inverted ? "text-white" : "text-[var(--text-primary)]"}
          opacity="0.9"
        />

        {/* Orbital Swoosh */}
        <path
          d="M11 45C17 51 47 36 53 24"
          stroke="url(#orbitGrad)"
          strokeWidth="2.4"
          strokeLinecap="round"
          opacity="0.85"
        />

        {/* AI Sparkle */}
        <path d="M53 12L54.2 15.2L57.5 16.5L54.2 17.8L53 21L51.8 17.8L48.5 16.5L51.8 15.2L53 12Z" fill="#22D3EE" />
      </svg>

      {/* Wordmark */}
      <div className="flex flex-col leading-none">
        <div className="flex items-center gap-1.5">
          <span className={`${textSize} font-extrabold tracking-tight ${inverted ? "text-white" : "text-[var(--text-primary)]"}`}>
            QYNTRA
          </span>
          <span className="px-2 py-0.5 rounded-lg bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-xs font-extrabold tracking-wide shadow-sm shadow-[#7C3AED]/30">
            AI
          </span>
        </div>
        {showTagline && (
          <span className={`text-[10px] tracking-[0.18em] uppercase mt-1 ${inverted ? "text-slate-300" : "text-[var(--text-secondary)]"}`}>
            Learn <span className="text-[#7C3AED]">•</span> Assess <span className="text-[#06B6D4]">•</span> Grow
          </span>
        )}
      </div>
    </div>
  );
}
