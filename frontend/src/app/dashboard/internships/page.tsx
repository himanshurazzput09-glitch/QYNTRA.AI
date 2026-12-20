"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { DashboardShell } from "@/components/DashboardShell";
import { EmptyState, LoadingSkeleton } from "@/components/UIHelpers";
import { QyntraLogo } from "@/components/QyntraLogo";
import { API_BASE, apiDownload, apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import {
  Award,
  Briefcase,
  Calendar,
  CheckCircle2,
  Clock,
  Download,
  ExternalLink,
  Lock,
  ShieldCheck,
  Sparkles,
  Trophy,
  TrendingUp,
} from "lucide-react";

interface Certificate {
  id: string;
  certificateNumber: string;
  studentName: string;
  title: string;
  issuedAt: string;
  score: number;
  verificationCode: string;
}

interface InternshipEnrollment {
  id: string;
  track: string;
  durationMonths: number;
  durationDays: number;
  startDate: string;
  targetEndDate: string;
  status: string;
  progressPercentage: number;
  assessmentPassed: boolean;
  codingSolved: boolean;
  interviewCompleted: boolean;
  projectSubmitted: boolean;
  projectTitle?: string;
  projectUrl?: string;
  projectSummary?: string;
  completedAt?: string;
  certificate?: Certificate | null;
}

const INTERNSHIP_TRACKS = [
  "Full Stack Software Engineering",
  "Python & AI Engineering",
  "Data Analytics & Business Intelligence",
  "ASP.NET Core Backend Engineering",
  "Frontend React & Next.js Development",
  "Cloud & DevOps Engineering",
  "Cybersecurity & Network Defense",
  "Mobile App Development (Flutter)",
  "Software Testing & QA Automation",
  "UI/UX Product Design",
  "HR & Talent Acquisition",
  "Digital Marketing & SEO",
  "Finance & Financial Analysis",
  "Business Analysis & Management",
];

const DURATIONS = [
  { months: 3, days: 90, label: "3 Months (90 Days)" },
  { months: 6, days: 180, label: "6 Months (180 Days)" },
  { months: 9, days: 270, label: "9 Months (270 Days)" },
  { months: 12, days: 365, label: "12 Months (365 Days)" },
];

export default function InternshipsPage() {
  const { showToast } = useToast();
  const [enrollments, setEnrollments] = useState<InternshipEnrollment[]>([]);
  const [loading, setLoading] = useState(true);
  const [track, setTrack] = useState(INTERNSHIP_TRACKS[0]);
  const [durationMonths, setDurationMonths] = useState(6);
  const [enrolling, setEnrolling] = useState(false);
  const [claimingId, setClaimingId] = useState<string | null>(null);
  const [submittingId, setSubmittingId] = useState<string | null>(null);

  const [projectDrafts, setProjectDrafts] = useState<
    Record<string, { title: string; url: string; summary: string }>
  >({});

  useEffect(() => {
    apiFetch<InternshipEnrollment[]>("/api/internships")
      .then(setEnrollments)
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  }, [showToast]);

  const enrollInternship = async () => {
    setEnrolling(true);
    try {
      const created = await apiFetch<InternshipEnrollment>("/api/internships/enroll", {
        method: "POST",
        body: JSON.stringify({ track, durationMonths }),
      });
      setEnrollments((prev) => [created, ...prev]);
      showToast(
        `Enrolled in ${created.durationMonths}-Month (${created.durationDays} Days) ${created.track} internship! Complete all 4 milestones to unlock your certificate.`,
        "success"
      );
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not enroll", "error");
    } finally {
      setEnrolling(false);
    }
  };

  const submitProject = async (id: string) => {
    const draft = projectDrafts[id] ?? { title: "", url: "", summary: "" };
    if (draft.title.trim().length < 3 || draft.summary.trim().length < 20) {
      showToast("Enter a project title (3+ chars) and summary (20+ chars).", "warning");
      return;
    }
    setSubmittingId(id);
    try {
      const updated = await apiFetch<InternshipEnrollment>(`/api/internships/${id}/submit-project`, {
        method: "POST",
        body: JSON.stringify({
          projectTitle: draft.title.trim(),
          projectUrl: draft.url.trim() || null,
          projectSummary: draft.summary.trim(),
        }),
      });
      setEnrollments((prev) => prev.map((e) => (e.id === id ? updated : e)));
      showToast("Capstone Project submitted! Check your milestone progress.", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to submit project", "error");
    } finally {
      setSubmittingId(null);
    }
  };

  const claimCertificate = async (id: string) => {
    setClaimingId(id);
    try {
      const updated = await apiFetch<InternshipEnrollment>(`/api/internships/${id}/claim-certificate`, {
        method: "POST",
      });
      setEnrollments((prev) => prev.map((e) => (e.id === id ? updated : e)));
      showToast(
        `Congratulations! Internship certificate issued: ${updated.certificate?.certificateNumber}`,
        "success"
      );
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Complete all 4 milestones first", "warning");
    } finally {
      setClaimingId(null);
    }
  };

  const selectedDuration = DURATIONS.find((d) => d.months === durationMonths) ?? DURATIONS[1];

  return (
    <DashboardShell>
      <div className="space-y-6">
        {/* Enroll in New Virtual Internship */}
        <div className="surface-card rounded-2xl p-6 bg-gradient-to-r from-[#7C3AED]/15 via-transparent to-[#06B6D4]/10 border border-[#7C3AED]/30 space-y-5">
          <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
            <div className="space-y-1.5">
              <div className="inline-flex items-center gap-1.5 text-xs font-semibold uppercase tracking-wider text-[#06B6D4]">
                <Briefcase className="w-4 h-4" /> QYNTRA AI Virtual Internship Program (3–12 Months)
              </div>
              <h1 className="text-2xl sm:text-3xl font-bold">Enroll & Complete Your Internship</h1>
              <p className="text-sm text-[var(--text-secondary)] max-w-2xl">
                Certificates are NOT given upfront. Enroll in a 3, 6, 9, or 12-month internship, complete all 4 practical milestones (Assessment, Coding Challenge, AI Interview &amp; Capstone Project), and then unlock your verified Internship Certificate.
              </p>
            </div>
            <div className="surface-card rounded-xl px-4 py-3 text-right shrink-0">
              <div className="text-xs text-[var(--text-secondary)]">Program Selection</div>
              <div className="font-bold text-[#06B6D4]">{selectedDuration.label}</div>
              <div className="text-xs font-medium text-[var(--text-primary)]">{track}</div>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-3 gap-3 items-end pt-1">
            <div>
              <label className="text-xs font-semibold text-[var(--text-secondary)] block mb-1">
                Internship Technology / Domain
              </label>
              <select
                aria-label="Internship Track"
                value={track}
                onChange={(e) => setTrack(e.target.value)}
                className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm font-medium"
              >
                {INTERNSHIP_TRACKS.map((t) => (
                  <option key={t} value={t}>
                    {t}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="text-xs font-semibold text-[var(--text-secondary)] block mb-1">
                Internship Duration (Months &amp; Days)
              </label>
              <select
                aria-label="Internship Duration"
                value={durationMonths}
                onChange={(e) => setDurationMonths(Number(e.target.value))}
                className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm font-medium"
              >
                {DURATIONS.map((d) => (
                  <option key={d.months} value={d.months}>
                    {d.label}
                  </option>
                ))}
              </select>
            </div>

            <button
              type="button"
              disabled={enrolling}
              onClick={enrollInternship}
              className="inline-flex items-center justify-center gap-2 px-5 py-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] disabled:opacity-50 text-white text-sm font-semibold shadow-sm"
            >
              <Briefcase className="w-4 h-4" />
              {enrolling ? "Enrolling..." : "Start / Enroll in Internship"}
            </button>
          </div>
        </div>

        {/* Enrolled Internships & Milestones */}
        <div className="space-y-6">
          <h2 className="text-lg font-bold flex items-center gap-2">
            <Award className="w-5 h-5 text-[#D4AF37]" /> My Internships ({enrollments.length})
          </h2>

          {loading ? (
            <LoadingSkeleton rows={2} />
          ) : enrollments.length === 0 ? (
            <EmptyState
              title="No Internships Enrolled Yet"
              description="Choose your domain and duration (3–12 months) above and click 'Start / Enroll in Internship' to begin your internship journey."
            />
          ) : (
            enrollments.map((enr) => {
              const draft = projectDrafts[enr.id] ?? { title: "", url: "", summary: "" };
              const allDone = enr.progressPercentage >= 100;

              return (
                <div key={enr.id} className="surface-card rounded-2xl p-6 space-y-5 border border-[var(--border-color)]">
                  {/* Enrollment Header & Progress */}
                  <div className="flex flex-wrap items-center justify-between gap-4">
                    <div>
                      <div className="flex items-center gap-2">
                        <span
                          className={`text-[11px] font-semibold px-2.5 py-0.5 rounded-full ${
                            enr.status === "Completed"
                              ? "bg-[#10B981]/20 text-[#10B981]"
                              : "bg-[#06B6D4]/20 text-[#06B6D4]"
                          }`}
                        >
                          {enr.status === "Completed" ? "Completed ✓" : "In Progress"}
                        </span>
                        <span className="text-xs text-[var(--text-secondary)]">
                          {enr.durationMonths} Months ({enr.durationDays} Days)
                        </span>
                      </div>
                      <h3 className="text-xl font-bold mt-1">{enr.track}</h3>
                      <p className="text-xs text-[var(--text-secondary)] mt-0.5">
                        Started:{" "}
                        {new Date(enr.startDate).toLocaleDateString("en-GB", {
                          day: "2-digit",
                          month: "short",
                          year: "numeric",
                        })}{" "}
                        • Target Completion:{" "}
                        {new Date(enr.targetEndDate).toLocaleDateString("en-GB", {
                          day: "2-digit",
                          month: "short",
                          year: "numeric",
                        })}
                      </p>
                    </div>

                    <div className="text-right">
                      <div className="text-xs text-[var(--text-secondary)]">Internship Progress</div>
                      <div className="text-2xl font-bold text-[#7C3AED]">{enr.progressPercentage}%</div>
                    </div>
                  </div>

                  {/* Progress Bar */}
                  <div className="w-full h-2.5 rounded-full bg-[var(--bg-primary)] overflow-hidden">
                    <div
                      className="h-full bg-gradient-to-r from-[#7C3AED] to-[#10B981] transition-all duration-500"
                      style={{ width: `${enr.progressPercentage}%` }}
                    />
                  </div>

                  {/* 4 Milestones Checklist */}
                  <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-3">
                    <div
                      className={`p-3.5 rounded-xl border ${
                        enr.assessmentPassed
                          ? "border-[#10B981]/40 bg-[#10B981]/5"
                          : "border-[var(--border-color)] bg-[var(--bg-primary)]"
                      }`}
                    >
                      <div className="flex items-center justify-between text-xs font-semibold">
                        <span>1. Skill Assessment</span>
                        {enr.assessmentPassed ? (
                          <CheckCircle2 className="w-4 h-4 text-[#10B981]" />
                        ) : (
                          <Clock className="w-4 h-4 text-amber-400" />
                        )}
                      </div>
                      <p className="text-[11px] text-[var(--text-secondary)] mt-1">
                        {enr.assessmentPassed ? "Passed skill assessment ✓" : "Pass at least 1 skill assessment"}
                      </p>
                      {!enr.assessmentPassed && (
                        <Link href="/dashboard/assessments" className="inline-flex items-center gap-1 text-[11px] text-[#06B6D4] mt-2 hover:underline">
                          Take Assessment <ExternalLink className="w-3 h-3" />
                        </Link>
                      )}
                    </div>

                    <div
                      className={`p-3.5 rounded-xl border ${
                        enr.codingSolved
                          ? "border-[#10B981]/40 bg-[#10B981]/5"
                          : "border-[var(--border-color)] bg-[var(--bg-primary)]"
                      }`}
                    >
                      <div className="flex items-center justify-between text-xs font-semibold">
                        <span>2. Coding Challenge</span>
                        {enr.codingSolved ? (
                          <CheckCircle2 className="w-4 h-4 text-[#10B981]" />
                        ) : (
                          <Clock className="w-4 h-4 text-amber-400" />
                        )}
                      </div>
                      <p className="text-[11px] text-[var(--text-secondary)] mt-1">
                        {enr.codingSolved ? "Accepted coding solution ✓" : "Solve 1 coding challenge"}
                      </p>
                      {!enr.codingSolved && (
                        <Link href="/dashboard/coding" className="inline-flex items-center gap-1 text-[11px] text-[#06B6D4] mt-2 hover:underline">
                          Open Coding Arena <ExternalLink className="w-3 h-3" />
                        </Link>
                      )}
                    </div>

                    <div
                      className={`p-3.5 rounded-xl border ${
                        enr.interviewCompleted
                          ? "border-[#10B981]/40 bg-[#10B981]/5"
                          : "border-[var(--border-color)] bg-[var(--bg-primary)]"
                      }`}
                    >
                      <div className="flex items-center justify-between text-xs font-semibold">
                        <span>3. AI Mock Interview</span>
                        {enr.interviewCompleted ? (
                          <CheckCircle2 className="w-4 h-4 text-[#10B981]" />
                        ) : (
                          <Clock className="w-4 h-4 text-amber-400" />
                        )}
                      </div>
                      <p className="text-[11px] text-[var(--text-secondary)] mt-1">
                        {enr.interviewCompleted ? "Completed AI interview ✓" : "Complete 1 AI video interview"}
                      </p>
                      {!enr.interviewCompleted && (
                        <Link href="/dashboard/interview" className="inline-flex items-center gap-1 text-[11px] text-[#06B6D4] mt-2 hover:underline">
                          Start AI Interview <ExternalLink className="w-3 h-3" />
                        </Link>
                      )}
                    </div>

                    <div
                      className={`p-3.5 rounded-xl border ${
                        enr.projectSubmitted
                          ? "border-[#10B981]/40 bg-[#10B981]/5"
                          : "border-[var(--border-color)] bg-[var(--bg-primary)]"
                      }`}
                    >
                      <div className="flex items-center justify-between text-xs font-semibold">
                        <span>4. Capstone Project</span>
                        {enr.projectSubmitted ? (
                          <CheckCircle2 className="w-4 h-4 text-[#10B981]" />
                        ) : (
                          <Clock className="w-4 h-4 text-amber-400" />
                        )}
                      </div>
                      <p className="text-[11px] text-[var(--text-secondary)] mt-1">
                        {enr.projectSubmitted
                          ? `Submitted: ${enr.projectTitle}`
                          : "Submit your real project below"}
                      </p>
                    </div>
                  </div>

                  {/* Capstone Project Submission Form (when not yet submitted) */}
                  {!enr.projectSubmitted && (
                    <div className="p-4 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] space-y-3">
                      <div className="text-xs font-semibold">Submit Your {enr.track} Capstone Project</div>
                      <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                        <input
                          type="text"
                          placeholder="Project Title (e.g. E-Commerce Microservice API)"
                          value={draft.title}
                          onChange={(e) =>
                            setProjectDrafts((prev) => ({
                              ...prev,
                              [enr.id]: { ...draft, title: e.target.value },
                            }))
                          }
                          className="px-3 py-2 rounded-lg bg-[var(--bg-secondary)] border border-[var(--border-color)] text-xs"
                        />
                        <input
                          type="url"
                          placeholder="GitHub Repo or Live Demo URL (optional)"
                          value={draft.url}
                          onChange={(e) =>
                            setProjectDrafts((prev) => ({
                              ...prev,
                              [enr.id]: { ...draft, url: e.target.value },
                            }))
                          }
                          className="px-3 py-2 rounded-lg bg-[var(--bg-secondary)] border border-[var(--border-color)] text-xs"
                        />
                      </div>
                      <textarea
                        rows={2}
                        placeholder="Describe what you built, tech stack used, and key results (min 20 characters)..."
                        value={draft.summary}
                        onChange={(e) =>
                          setProjectDrafts((prev) => ({
                            ...prev,
                            [enr.id]: { ...draft, summary: e.target.value },
                          }))
                        }
                        className="w-full px-3 py-2 rounded-lg bg-[var(--bg-secondary)] border border-[var(--border-color)] text-xs"
                      />
                      <button
                        type="button"
                        disabled={submittingId === enr.id}
                        onClick={() => submitProject(enr.id)}
                        className="px-4 py-2 rounded-xl bg-[#06B6D4] hover:bg-cyan-600 text-white text-xs font-semibold disabled:opacity-50"
                      >
                        {submittingId === enr.id ? "Submitting..." : "Submit Capstone Project"}
                      </button>
                    </div>
                  )}

                  {/* Claim Certificate Bar (LOCKED until 100% completed!) */}
                  {!enr.certificate ? (
                    <div className="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-[var(--border-color)]">
                      <div className="text-xs text-[var(--text-secondary)] flex items-center gap-2">
                        {allDone ? (
                          <CheckCircle2 className="w-4 h-4 text-[#10B981]" />
                        ) : (
                          <Lock className="w-4 h-4 text-amber-400" />
                        )}
                        {allDone
                          ? "All 4 internship milestones completed! You can now claim your official certificate."
                          : "Certificate Locked: Complete all 4 milestones (100%) above to unlock your Internship Certificate."}
                      </div>
                      <button
                        type="button"
                        disabled={!allDone || claimingId === enr.id}
                        onClick={() => claimCertificate(enr.id)}
                        className={`inline-flex items-center gap-1.5 px-4 py-2 rounded-xl text-xs font-semibold transition-all ${
                          allDone
                            ? "bg-[#10B981] hover:bg-emerald-600 text-white"
                            : "bg-[var(--bg-primary)] text-[var(--text-secondary)] border border-[var(--border-color)] opacity-60 cursor-not-allowed"
                        }`}
                      >
                        {allDone ? <Sparkles className="w-3.5 h-3.5" /> : <Lock className="w-3.5 h-3.5" />}
                        {claimingId === enr.id ? "Issuing Certificate..." : "Claim Internship Certificate"}
                      </button>
                    </div>
                  ) : (
                    /* Official Issued Internship Certificate Preview (Executive Ivory/Gold/Emerald Format) */
                    <div className="space-y-3 pt-2">
                      <div className="relative rounded-2xl bg-[#FAFBFD] text-[#0F172A] p-3 sm:p-4 shadow-2xl border-2 border-[#D4AF37] overflow-hidden">
                        <div className="border-2 border-[#0B1B3B]/80 rounded-xl p-5 sm:p-8 relative bg-gradient-to-br from-white via-[#F8FAFC] to-[#ECFDF5]">
                          {/* Sleek Split Header: Compact Brand Badge + Center Emblem + Compact ID Pill */}
                          <div className="flex flex-wrap items-start justify-between gap-4">
                            <div className="space-y-1.5">
                              <div className="bg-[#0B1B3B] text-white px-4 py-2.5 rounded-xl border border-[#D4AF37]/70 shadow-md inline-block">
                                <QyntraLogo size="sm" showTagline inverted />
                              </div>
                            </div>

                            <div className="bg-[#0B1B3B] text-white px-4 py-2 rounded-xl border-2 border-[#D4AF37] flex items-center gap-2 shadow-md">
                              <CheckCircle2 className="w-4 h-4 text-[#D4AF37]" />
                              <div>
                                <div className="text-[9px] uppercase tracking-wider text-[#D4AF37] font-bold">
                                  Internship Certificate ID
                                </div>
                                <div className="text-xs font-mono font-bold">
                                  {enr.certificate.certificateNumber}
                                </div>
                              </div>
                            </div>
                          </div>

                          <div className="text-center mt-6 space-y-2.5">
                            <h2 className="text-2xl sm:text-3xl font-serif font-bold text-[#0B1B3B] tracking-tight">
                              INTERNSHIP COMPLETION CERTIFICATE
                            </h2>
                            <div className="inline-block bg-[#10B981] text-white text-[10px] font-bold tracking-[0.22em] px-5 py-1 rounded-md shadow-sm uppercase">
                              Verified Industry Internship • {enr.durationMonths} Months ({enr.durationDays} Days)
                            </div>

                            <p className="text-xs sm:text-sm text-[#475569] pt-2">This is to proudly certify that</p>
                            <div className="text-2xl sm:text-4xl font-serif italic font-bold text-[#1E3A8A] border-b-2 border-[#D4AF37] inline-block px-6 pb-1">
                              {enr.certificate.studentName}
                            </div>

                            <p className="text-xs sm:text-sm text-[#1E293B] max-w-2xl mx-auto pt-1 leading-relaxed">
                              has successfully completed a{" "}
                              <strong>
                                {enr.durationMonths}-Month ({enr.durationDays} Days) Virtual Internship
                              </strong>{" "}
                              in <strong>{enr.track}</strong> from{" "}
                              <strong>
                                {new Date(enr.startDate).toLocaleDateString("en-GB", {
                                  day: "2-digit",
                                  month: "short",
                                  year: "numeric",
                                })}
                              </strong>{" "}
                              to{" "}
                              <strong>
                                {new Date(enr.certificate.issuedAt).toLocaleDateString("en-GB", {
                                  day: "2-digit",
                                  month: "short",
                                  year: "numeric",
                                })}
                              </strong>{" "}
                              with <strong>QYNTRA AI</strong>.
                            </p>
                          </div>

                          {/* Structured Internship Record Box */}
                          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3 mt-6 p-4 rounded-xl bg-white border border-[#CBD5E1] text-left">
                            <div>
                              <div className="text-[10px] uppercase tracking-wider text-[#64748B] font-bold">
                                Internship Domain
                              </div>
                              <div className="text-xs font-bold text-[#0B1B3B] mt-0.5">{enr.track}</div>
                            </div>
                            <div>
                              <div className="text-[10px] uppercase tracking-wider text-[#64748B] font-bold">
                                Duration
                              </div>
                              <div className="text-xs font-bold text-[#10B981] mt-0.5">
                                {enr.durationMonths} Months ({enr.durationDays} Days)
                              </div>
                            </div>
                            <div>
                              <div className="text-[10px] uppercase tracking-wider text-[#64748B] font-bold">
                                Capstone Project
                              </div>
                              <div className="text-xs font-bold text-[#0B1B3B] mt-0.5">
                                {enr.projectTitle || "Verified Industry Project"}
                              </div>
                            </div>
                            <div>
                              <div className="text-[10px] uppercase tracking-wider text-[#64748B] font-bold">
                                Performance Score
                              </div>
                              <div className="text-xs font-bold text-[#7C3AED] mt-0.5">
                                {enr.certificate.score.toFixed(1)}% (
                                {enr.certificate.score >= 90
                                  ? "Excellent"
                                  : enr.certificate.score >= 75
                                  ? "Distinction"
                                  : "Verified"}
                                )
                              </div>
                            </div>
                          </div>

                          <div className="mt-7 pt-5 border-t border-[#CBD5E1]/70 flex flex-col sm:flex-row items-center justify-between gap-6">
                            <div className="bg-[#F1F5F9] border border-[#CBD5E1] rounded-xl p-3 flex items-center gap-3 text-left">
                              <img
                                src={`${API_BASE}/api/certificates/qr/${encodeURIComponent(enr.certificate.verificationCode)}`}
                                alt="Scan QR to verify internship certificate"
                                className="w-16 h-16 rounded-lg bg-white p-1 border border-[#CBD5E1] shrink-0"
                              />
                              <div>
                                <div className="text-[10px] uppercase tracking-wider text-[#64748B] font-semibold">
                                  Scan QR to Verify
                                </div>
                                <div className="text-[11px] font-semibold text-[#0B1B3B]">
                                  QYNTRA AI
                                </div>
                                <div className="text-xs font-mono font-bold text-[#0284C7] mt-0.5">
                                  {enr.certificate.verificationCode}
                                </div>
                              </div>
                            </div>

                            <div className="w-20 h-20 rounded-full border-4 border-[#10B981] bg-[#0B1B3B] text-[#10B981] flex flex-col items-center justify-center shadow-lg">
                              <ShieldCheck className="w-6 h-6" />
                              <span className="text-[8px] font-bold tracking-wider uppercase mt-0.5">Verified</span>
                            </div>

                            <div className="text-center sm:text-right">
                              <img
                                src="/signature.png"
                                alt="Himanshu Kumar Singh Signature"
                                className="h-10 sm:h-12 w-auto object-contain mx-auto sm:ml-auto sm:mr-0 mb-1"
                              />
                              <div className="w-44 h-[1.5px] bg-[#0B1B3B] my-1 mx-auto sm:ml-auto sm:mr-0" />
                              <div className="text-xs font-bold text-[#0B1B3B]">Himanshu Kumar Singh</div>
                              <div className="text-[11px] text-[#64748B]">
                                CEO and Founder, QYNTRA AI
                              </div>
                            </div>
                          </div>
                        </div>
                      </div>

                      <div className="flex justify-end gap-3">
                        <a
                          href={`/verify-certificate?code=${enr.certificate.verificationCode}`}
                          className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl border border-[var(--border-color)] text-xs font-semibold hover:bg-[var(--bg-elevated)]"
                        >
                          <ShieldCheck className="w-3.5 h-3.5 text-[#10B981]" /> Verify Certificate
                        </a>
                        <button
                          onClick={() =>
                            apiDownload(
                              `/api/certificates/${enr.certificate!.id}/download`,
                              `${enr.certificate!.certificateNumber}.pdf`
                            )
                          }
                          className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] text-white text-xs font-semibold"
                        >
                          <Download className="w-3.5 h-3.5" /> Download Internship PDF
                        </button>
                      </div>
                    </div>
                  )}
                </div>
              );
            })
          )}
        </div>
      </div>
    </DashboardShell>
  );
}
