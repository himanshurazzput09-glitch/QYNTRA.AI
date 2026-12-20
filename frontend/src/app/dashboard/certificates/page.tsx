"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { EmptyState, LoadingSkeleton } from "@/components/UIHelpers";
import { QyntraLogo } from "@/components/QyntraLogo";
import { API_BASE, apiDownload, apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import Link from "next/link";
import { Award, Briefcase, Calendar, CheckCircle2, Download, ShieldCheck, Trophy, TrendingUp } from "lucide-react";

interface Certificate {
  id: string;
  certificateNumber: string;
  studentName: string;
  title: string;
  issuedAt: string;
  score: number;
  verificationCode: string;
}

export default function CertificatesPage() {
  const { showToast } = useToast();
  const [certs, setCerts] = useState<Certificate[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    apiFetch<Certificate[]>("/api/certificates")
      .then((all) =>
        setCerts(
          all.filter(
            (c) =>
              !c.certificateNumber.startsWith("QYN-INT-") &&
              !c.title.toLowerCase().includes("internship")
          )
        )
      )
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  }, [showToast]);

  return (
    <DashboardShell>
      <div className="space-y-6">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h1 className="text-2xl font-bold">My Verified Certificates</h1>
            <p className="text-sm text-[var(--text-secondary)]">
              Earned automatically upon passing assessments, completing courses, or finishing a virtual internship.
            </p>
          </div>
          <Link
            href="/dashboard/internships"
            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-[#7C3AED]/15 text-[#7C3AED] border border-[#7C3AED]/30 hover:bg-[#7C3AED]/25 text-xs font-semibold"
          >
            <Briefcase className="w-3.5 h-3.5" /> 3–12 Month Internships →
          </Link>
        </div>

        {loading ? (
          <LoadingSkeleton rows={2} />
        ) : certs.length === 0 ? (
          <EmptyState
            title="No Certificates Yet"
            description="Pass an assessment at or above its passing threshold, or complete 100% of a course to earn a verified PDF certificate."
          />
        ) : (
          <div className="space-y-8">
            {certs.map((c) => {
              const perfLabel = c.score >= 90 ? "Excellent" : c.score >= 75 ? "Distinction" : "Verified";
              return (
                <div key={c.id} className="space-y-3">
                  {/* Visual Certificate Preview matching Gold/Navy/Purple Design */}
                  <div className="relative rounded-2xl bg-[#FAFBFD] text-[#0F172A] p-3 sm:p-4 shadow-2xl border-2 border-[#D4AF37] overflow-hidden">
                    <div className="border-2 border-[#0B1B3B]/80 rounded-xl p-6 sm:p-10 relative bg-gradient-to-br from-white via-[#F8FAFC] to-[#EEF2FF]">
                      {/* Decorative Top-Left Navy/Gold Accent */}
                      <div className="flex flex-wrap items-start justify-between gap-4">
                        <div className="bg-[#0B1B3B] text-white px-4 py-2.5 rounded-xl border border-[#D4AF37]/60 shadow-md">
                          <QyntraLogo size="sm" showTagline inverted />
                        </div>

                        <div className="bg-[#0B1B3B] text-white px-4 py-2 rounded-xl border-2 border-[#D4AF37] flex items-center gap-2 shadow-md">
                          <CheckCircle2 className="w-4 h-4 text-[#D4AF37]" />
                          <div>
                            <div className="text-[9px] uppercase tracking-wider text-[#D4AF37] font-bold">Certificate ID</div>
                            <div className="text-xs font-mono font-bold">{c.certificateNumber}</div>
                          </div>
                        </div>
                      </div>

                      {/* Center Certificate Body */}
                      <div className="text-center mt-6 space-y-2.5">
                        <div className="flex justify-center">
                          <div className="w-12 h-12 rounded-full bg-[#D4AF37]/20 border border-[#D4AF37] flex items-center justify-center text-[#B45309]">
                            <Award className="w-6 h-6" />
                          </div>
                        </div>
                        <h2 className="text-3xl sm:text-4xl font-serif font-bold text-[#0B1B3B] tracking-tight">
                          Certificate
                        </h2>
                        <div className="inline-block bg-gradient-to-r from-[#D4AF37] via-[#F3E5AB] to-[#D4AF37] text-[#0B1B3B] text-[11px] font-bold tracking-[0.25em] px-6 py-1 rounded-md shadow-sm">
                          OF COMPLETION
                        </div>

                        <p className="text-xs sm:text-sm text-[#475569] pt-2">This is to certify that</p>
                        <div className="text-2xl sm:text-4xl font-serif italic font-bold text-[#1E3A8A] border-b-2 border-[#D4AF37] inline-block px-6 pb-1">
                          {c.studentName}
                        </div>

                        <p className="text-xs sm:text-sm text-[#475569] pt-1">has successfully completed the</p>
                        <div className="text-lg sm:text-xl font-bold text-[#0B1B3B]">{c.title}</div>
                        <p className="text-xs sm:text-sm text-[#475569]">
                          with an outstanding score of{" "}
                          <span className="inline-block px-2.5 py-0.5 rounded-full bg-[#7C3AED] text-white font-bold text-xs">
                            {c.score.toFixed(1)}%
                          </span>{" "}
                          and has demonstrated excellent knowledge and skills.
                        </p>
                      </div>

                      {/* 3-Column Structured Record Box */}
                      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4 mt-7 p-4 rounded-xl bg-white border border-[#CBD5E1] text-center shadow-sm">
                        <div className="flex flex-col items-center">
                          <div className="flex items-center gap-1.5 text-[11px] uppercase tracking-wider text-[#64748B] font-bold">
                            <Trophy className="w-3.5 h-3.5 text-[#7C3AED]" /> Score Achieved
                          </div>
                          <div className="text-xl font-bold text-[#7C3AED] mt-1">{c.score.toFixed(1)}%</div>
                        </div>

                        <div className="flex flex-col items-center">
                          <div className="flex items-center gap-1.5 text-[11px] uppercase tracking-wider text-[#64748B] font-bold">
                            <Calendar className="w-3.5 h-3.5 text-[#0B1B3B]" /> Completion Date
                          </div>
                          <div className="text-sm font-bold text-[#0B1B3B] mt-1.5">
                            {new Date(c.issuedAt).toLocaleDateString("en-GB", { day: "2-digit", month: "short", year: "numeric" })}
                          </div>
                        </div>

                        <div className="flex flex-col items-center">
                          <div className="flex items-center gap-1.5 text-[11px] uppercase tracking-wider text-[#64748B] font-bold">
                            <TrendingUp className="w-3.5 h-3.5 text-[#10B981]" /> Performance Level
                          </div>
                          <span className="mt-1.5 px-3 py-0.5 rounded-full bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-xs font-bold">
                            {perfLabel}
                          </span>
                        </div>
                      </div>

                      {/* Bottom Row: QR Card + Gold Seal + Signature */}
                      <div className="mt-7 pt-5 border-t border-[#CBD5E1]/70 flex flex-col sm:flex-row items-center justify-between gap-6">
                        <div className="bg-[#F1F5F9] border border-[#CBD5E1] rounded-xl p-3 flex items-center gap-3 text-left">
                          <img
                            src={`${API_BASE}/api/certificates/qr/${encodeURIComponent(c.verificationCode)}`}
                            alt="Scan QR to verify certificate"
                            className="w-16 h-16 rounded-lg bg-white p-1 border border-[#CBD5E1] shrink-0"
                          />
                          <div>
                            <div className="text-[10px] uppercase tracking-wider text-[#64748B] font-semibold">
                              Scan QR to Verify
                            </div>
                            <div className="text-xs font-mono font-bold text-[#0284C7] mt-0.5">{c.verificationCode}</div>
                            <div className="text-[10px] text-[#64748B]">qyntra.ai/verify-certificate</div>
                          </div>
                        </div>

                        <div className="w-20 h-20 rounded-full border-4 border-[#D4AF37] bg-[#0B1B3B] text-[#D4AF37] flex flex-col items-center justify-center shadow-lg shrink-0">
                          <ShieldCheck className="w-6 h-6" />
                          <span className="text-[8px] font-bold tracking-wider uppercase mt-0.5">Verified</span>
                        </div>

                        <div className="text-center sm:text-right">
                          <img
                            src="/signature.png"
                            alt="Himanshu Kumar Singh Signature"
                            className="h-10 sm:h-12 w-auto object-contain mx-auto sm:ml-auto sm:mr-0 mb-1"
                          />
                          <div className="w-44 h-[1.5px] bg-[#0B1B3B] mx-auto sm:ml-auto sm:mr-0" />
                          <div className="text-xs font-bold text-[#0B1B3B] mt-1">Himanshu Kumar Singh</div>
                          <div className="text-[10px] font-semibold text-[#475569]">
                            CEO and Founder, QYNTRA AI
                          </div>
                        </div>
                      </div>
                    </div>
                  </div>

                  {/* Download PDF Action */}
                  <div className="flex justify-end">
                    <button
                      onClick={() => apiDownload(`/api/certificates/${c.id}/download`, `${c.certificateNumber}.pdf`)}
                      className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-xs font-semibold shadow-md hover:opacity-95"
                    >
                      <Download className="w-4 h-4" /> Download Official PDF
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </div>
    </DashboardShell>
  );
}
