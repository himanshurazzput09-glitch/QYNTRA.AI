"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { ErrorState, LoadingSkeleton } from "@/components/UIHelpers";
import { apiDownload, apiFetch } from "@/lib/api";
import { useAuth, useToast } from "@/context/Providers";
import { Shield, Users, Brain, BookOpen, Award, Search, CheckCircle2, XCircle, Download, Briefcase, PlusCircle, Trash2 } from "lucide-react";

interface AdminOverview {
  totalUsers: number;
  activeUsers: number;
  totalAssessments: number;
  totalAttempts: number;
  totalCourses: number;
  totalQuestions: number;
  totalCodingProblems: number;
  totalCertificates: number;
  recentAuditLogs: { type: string; title: string; subtitle: string; timestamp: string }[];
}

interface AdminUser {
  id: string;
  fullName: string;
  email: string;
  role: string;
  isActive: boolean;
  createdAt: string;
}

interface AdminCert {
  id: string;
  certificateNumber: string;
  studentName: string;
  title: string;
  issuedAt: string;
  score: number;
  verificationCode: string;
  isValid: boolean;
}

interface AdminInternship {
  id: string;
  studentName: string;
  studentEmail: string;
  track: string;
  durationMonths: number;
  durationDays: number;
  status: string;
  projectTitle?: string;
  projectUrl?: string;
  projectSummary?: string;
}

interface AdminCourse {
  id: string;
  title: string;
  categoryName: string;
  difficulty: string;
  estimatedHours: number;
  isPublished: boolean;
}

interface SkillCat {
  id: string;
  name: string;
}

interface AssessmentOpt {
  id: string;
  title: string;
  skillName: string;
}

interface AdminTutorAnalytics {
  totalTutorUsers: number;
  dailyActiveUsers: number;
  totalQuestions: number;
  totalConversations: number;
  errorCount: number;
  modelConfigured: string;
  aiApiKeyConfigured: boolean;
  dailyMessageLimitPerUser: number;
  popularSubjects: { subject: string; count: number }[];
}

export default function AdminPage() {
  const { user, refreshUser } = useAuth();
  const { showToast } = useToast();
  const [overview, setOverview] = useState<AdminOverview | null>(null);
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [certs, setCerts] = useState<AdminCert[]>([]);
  const [internships, setInternships] = useState<AdminInternship[]>([]);
  const [courses, setCourses] = useState<AdminCourse[]>([]);
  const [skillCats, setSkillCats] = useState<SkillCat[]>([]);
  const [assessments, setAssessments] = useState<AssessmentOpt[]>([]);
  const [tutorStats, setTutorStats] = useState<AdminTutorAnalytics | null>(null);

  const [newCourseCatId, setNewCourseCatId] = useState("");
  const [newCourseTitle, setNewCourseTitle] = useState("");
  const [newCourseSummary, setNewCourseSummary] = useState("");
  const [newCourseHours, setNewCourseHours] = useState(10);

  const [qAsmtId, setQAsmtId] = useState("");
  const [qText, setQText] = useState("");
  const [qTopic, setQTopic] = useState("Core Concepts");
  const [qOpt1, setQOpt1] = useState("");
  const [qOpt2, setQOpt2] = useState("");
  const [qOpt3, setQOpt3] = useState("");
  const [qOpt4, setQOpt4] = useState("");
  const [qExp, setQExp] = useState("");

  const [verifyCode, setVerifyCode] = useState("");
  const [verifiedCert, setVerifiedCert] = useState<AdminCert | null>(null);
  const [verifyError, setVerifyError] = useState("");
  const [interviewCats, setInterviewCats] = useState<{ id: string; name: string; roles: { id: string; name: string }[] }[]>([]);
  const [newRoleCatId, setNewRoleCatId] = useState("");
  const [newRoleName, setNewRoleName] = useState("");
  const [newRoleSkills, setNewRoleSkills] = useState("");
  const [adminName, setAdminName] = useState(user?.fullName || "Himanshu Kumar Singh");
  const [adminEmail, setAdminEmail] = useState(user?.email || "");
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  const load = () => {
    setLoading(true);
    Promise.all([
      apiFetch<AdminOverview>("/api/admin/overview"),
      apiFetch<AdminUser[]>("/api/admin/users"),
      apiFetch<{ id: string; name: string; roles: { id: string; name: string }[] }[]>("/api/interviews/categories"),
      apiFetch<AdminCert[]>("/api/admin/certificates").catch(() => [] as AdminCert[]),
      apiFetch<AdminInternship[]>("/api/admin/internships").catch(() => [] as AdminInternship[]),
      apiFetch<AdminCourse[]>("/api/courses").catch(() => [] as AdminCourse[]),
      apiFetch<SkillCat[]>("/api/skills").catch(() => [] as SkillCat[]),
      apiFetch<AssessmentOpt[]>("/api/assessments").catch(() => [] as AssessmentOpt[]),
      apiFetch<AdminTutorAnalytics>("/api/admin/tutor-analytics").catch(() => null),
    ])
      .then(([ov, us, cats, certList, intList, crsList, skCats, asmtList, tStats]) => {
        setOverview(ov);
        setUsers(us);
        setInterviewCats(cats);
        setCerts(certList);
        setInternships(intList);
        setCourses(crsList);
        setSkillCats(skCats);
        setAssessments(asmtList);
        setTutorStats(tStats);
        if (cats[0] && !newRoleCatId) setNewRoleCatId(cats[0].id);
        if (skCats[0] && !newCourseCatId) setNewCourseCatId(skCats[0].id);
        if (asmtList[0] && !qAsmtId) setQAsmtId(asmtList[0].id);
      })
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false));
  };

  useEffect(() => {
    if (user?.role === "Admin") load();
    else setLoading(false);
  }, [user]);

  const toggleActive = async (id: string) => {
    await apiFetch(`/api/admin/users/${id}/toggle-active`, { method: "PATCH" });
    showToast("User status updated.", "success");
    load();
  };

  const changeRole = async (id: string, role: string) => {
    await apiFetch(`/api/admin/users/${id}/role`, {
      method: "PATCH",
      body: JSON.stringify({ role }),
    });
    showToast(`Role updated to ${role}.`, "success");
    load();
  };

  return (
    <DashboardShell>
      {user?.role !== "Admin" ? (
        <ErrorState message="Access Denied: Administrator role required." />
      ) : loading ? (
        <LoadingSkeleton rows={4} />
      ) : error || !overview ? (
        <ErrorState message={error || "Failed to load admin console"} onRetry={load} />
      ) : (
        <div className="space-y-6">
          <div className="flex items-center gap-2.5">
            <Shield className="w-6 h-6 text-[#06B6D4]" />
            <h1 className="text-2xl font-bold">Admin Management Console</h1>
          </div>

          <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
            {[
              { label: "Total Users (Active)", val: `${overview.totalUsers} (${overview.activeUsers})`, icon: Users },
              { label: "Assessments / Qs", val: `${overview.totalAssessments} / ${overview.totalQuestions}`, icon: Brain },
              { label: "Courses / Problems", val: `${overview.totalCourses} / ${overview.totalCodingProblems}`, icon: BookOpen },
              { label: "Certificates Issued", val: overview.totalCertificates, icon: Award },
            ].map((k) => (
              <div key={k.label} className="surface-card rounded-2xl p-4">
                <div className="flex justify-between text-xs text-[var(--text-secondary)]">
                  <span>{k.label}</span>
                  <k.icon className="w-4 h-4 text-[#06B6D4]" />
                </div>
                <div className="text-xl font-bold mt-2">{k.val}</div>
              </div>
            ))}
          </div>

          <div className="surface-card rounded-2xl p-6 space-y-4 overflow-x-auto">
            <h2 className="font-semibold text-base">User & Role Management</h2>
            <table className="w-full text-sm text-left">
              <thead className="text-xs text-[var(--text-secondary)] border-b border-[var(--border-color)]">
                <tr>
                  <th className="py-2 pr-4">Name</th>
                  <th className="py-2 pr-4">Email</th>
                  <th className="py-2 pr-4">Role</th>
                  <th className="py-2 pr-4">Status</th>
                  <th className="py-2">Action</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[var(--border-color)]">
                {users.map((u) => (
                  <tr key={u.id}>
                    <td className="py-3 pr-4 font-medium">{u.fullName}</td>
                    <td className="py-3 pr-4 text-[var(--text-secondary)]">{u.email}</td>
                    <td className="py-3 pr-4">
                      <select
                        value={u.role}
                        onChange={(e) => changeRole(u.id, e.target.value)}
                        className="px-2 py-1 rounded-lg bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs"
                      >
                        <option value="Student">Student</option>
                        <option value="Instructor">Instructor</option>
                        <option value="Admin">Admin</option>
                      </select>
                    </td>
                    <td className="py-3 pr-4">
                      <span className={`text-xs font-semibold ${u.isActive ? "text-[#10B981]" : "text-red-400"}`}>
                        {u.isActive ? "Active" : "Deactivated"}
                      </span>
                    </td>
                    <td className="py-3">
                      <button
                        onClick={() => toggleActive(u.id)}
                        className="px-3 py-1 rounded-lg border border-[var(--border-color)] text-xs hover:bg-[var(--bg-elevated)]"
                      >
                        {u.isActive ? "Deactivate" : "Activate"}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="surface-card rounded-2xl p-6 space-y-4">
            <h2 className="font-semibold text-base">Admin Account Security (Change Name, Email ID & Password)</h2>
            <p className="text-xs text-[var(--text-secondary)]">
              Update your Admin login email and password. Future Admin logins will send a 6-digit verification code to your email.
            </p>
            <form
              onSubmit={async (e) => {
                e.preventDefault();
                try {
                  await apiFetch("/api/admin/update-credentials", {
                    method: "POST",
                    body: JSON.stringify({
                      currentPassword,
                      fullName: adminName,
                      newEmail: adminEmail,
                      newPassword: newPassword.trim() || null,
                    }),
                  });
                  await refreshUser();
                  setCurrentPassword("");
                  setNewPassword("");
                  showToast("Admin credentials updated!", "success");
                  load();
                } catch (err) {
                  showToast(err instanceof Error ? err.message : "Failed to update credentials", "error");
                }
              }}
              className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-3"
            >
              <input value={adminName} onChange={(e) => setAdminName(e.target.value)} placeholder="Admin Full Name" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <input type="email" value={adminEmail} onChange={(e) => setAdminEmail(e.target.value)} placeholder="New Admin Email" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <input type="password" required value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} placeholder="Current Password *" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <input type="password" value={newPassword} onChange={(e) => setNewPassword(e.target.value)} placeholder="New Password (optional)" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <button type="submit" className="px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold">Update Admin Security</button>
            </form>
          </div>

          <div className="surface-card rounded-2xl p-6 space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div>
                <h2 className="font-semibold text-base">AI Tutor Analytics (Privacy-Safe Aggregates)</h2>
                <p className="text-xs text-[var(--text-secondary)]">Private student conversations are never exposed to admins.</p>
              </div>
              {tutorStats && (
                <span className={`px-2.5 py-1 rounded-full text-[11px] font-semibold ${tutorStats.aiApiKeyConfigured ? "bg-[#10B981]/15 text-[#10B981]" : "bg-amber-500/15 text-amber-400"}`}>
                  {tutorStats.modelConfigured} • {tutorStats.aiApiKeyConfigured ? "API Connected" : "API Key Missing"}
                </span>
              )}
            </div>
            {tutorStats && (
              <>
                <div className="grid grid-cols-2 md:grid-cols-5 gap-3">
                  {[
                    { label: "Total Tutor Users", val: tutorStats.totalTutorUsers },
                    { label: "Daily Active Users", val: tutorStats.dailyActiveUsers },
                    { label: "Total Questions", val: tutorStats.totalQuestions },
                    { label: "API Errors", val: tutorStats.errorCount },
                    { label: "Free Limit / Day", val: tutorStats.dailyMessageLimitPerUser },
                  ].map((item) => (
                    <div key={item.label} className="p-3 rounded-xl bg-[var(--bg-elevated)]">
                      <div className="text-[11px] text-[var(--text-secondary)]">{item.label}</div>
                      <div className="text-lg font-bold mt-0.5">{item.val}</div>
                    </div>
                  ))}
                </div>
                {tutorStats.popularSubjects.length > 0 && (
                  <div className="flex flex-wrap gap-2">
                    {tutorStats.popularSubjects.map((s) => (
                      <span key={s.subject} className="px-2.5 py-1 rounded-full text-xs bg-[var(--bg-elevated)] border border-[var(--border-color)]">
                        {s.subject}: <strong>{s.count}</strong>
                      </span>
                    ))}
                  </div>
                )}
              </>
            )}
          </div>

          <div className="surface-card rounded-2xl p-6 space-y-4">
            <h2 className="font-semibold text-base">Interview Categories & Job Roles ({interviewCats.reduce((a, c) => a + c.roles.length, 0)} Roles)</h2>
            <form
              onSubmit={async (e) => {
                e.preventDefault();
                if (!newRoleCatId || !newRoleName.trim()) return;
                await apiFetch("/api/admin/interview-roles", {
                  method: "POST",
                  body: JSON.stringify({ categoryId: newRoleCatId, name: newRoleName.trim(), defaultSkillsCsv: newRoleSkills.trim(), isPopular: false }),
                });
                setNewRoleName("");
                setNewRoleSkills("");
                showToast("Job role added to Universal Interview catalog!", "success");
                load();
              }}
              className="grid grid-cols-1 sm:grid-cols-4 gap-3"
            >
              <select value={newRoleCatId} onChange={(e) => setNewRoleCatId(e.target.value)} className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs">
                {interviewCats.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
              <input value={newRoleName} onChange={(e) => setNewRoleName(e.target.value)} required placeholder="New Job Role (e.g. Prompt Engineer)" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <input value={newRoleSkills} onChange={(e) => setNewRoleSkills(e.target.value)} placeholder="Default skills (comma separated)" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <button type="submit" className="px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold">Add Job Role</button>
            </form>
          </div>

          {/* Verify & Manage Certificates Section */}
          <div className="surface-card rounded-2xl p-6 space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h2 className="font-semibold text-base flex items-center gap-2">
                <Award className="w-5 h-5 text-[#D4AF37]" /> Verify &amp; Manage Certificates ({certs.length})
              </h2>
            </div>

            <form
              onSubmit={async (e) => {
                e.preventDefault();
                if (!verifyCode.trim()) return;
                setVerifyError("");
                setVerifiedCert(null);
                try {
                  const res = await apiFetch<AdminCert>(`/api/certificates/verify/${encodeURIComponent(verifyCode.trim())}`);
                  setVerifiedCert(res);
                } catch (err) {
                  setVerifyError(err instanceof Error ? err.message : "Certificate not found.");
                }
              }}
              className="flex flex-col sm:flex-row gap-2"
            >
              <div className="relative flex-1">
                <Search className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-1/2 -translate-y-1/2" />
                <input
                  value={verifyCode}
                  onChange={(e) => setVerifyCode(e.target.value)}
                  placeholder="Enter Certificate ID (e.g. QYN-INT-6M-...) or Verification Code (VER-...)"
                  className="w-full pl-9 pr-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs"
                />
              </div>
              <button
                type="submit"
                className="px-4 py-2 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] text-white text-xs font-semibold"
              >
                Verify Certificate
              </button>
            </form>

            {verifiedCert && (
              <div
                className={`p-4 rounded-xl border text-xs flex flex-wrap items-center justify-between gap-3 ${
                  verifiedCert.isValid
                    ? "border-[#10B981]/40 bg-[#10B981]/10"
                    : "border-red-500/40 bg-red-500/10"
                }`}
              >
                <div className="space-y-1">
                  <div className={`font-bold flex items-center gap-1.5 ${verifiedCert.isValid ? "text-[#10B981]" : "text-red-400"}`}>
                    {verifiedCert.isValid ? <CheckCircle2 className="w-4 h-4" /> : <XCircle className="w-4 h-4" />}
                    {verifiedCert.isValid ? "Valid QYNTRA AI Certificate" : "Revoked Certificate"}
                  </div>
                  <div className="font-semibold text-sm">{verifiedCert.studentName}</div>
                  <div className="text-[#06B6D4]">{verifiedCert.title}</div>
                  <div className="text-[var(--text-secondary)]">
                    ID: {verifiedCert.certificateNumber} • Code: {verifiedCert.verificationCode} • Score: {verifiedCert.score.toFixed(1)}%
                  </div>
                </div>
                <button
                  type="button"
                  onClick={() => apiDownload(`/api/certificates/${verifiedCert.id}/download`, `${verifiedCert.certificateNumber}.pdf`)}
                  className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-[#7C3AED] text-white text-xs font-semibold"
                >
                  <Download className="w-3.5 h-3.5" /> PDF
                </button>
              </div>
            )}

            {verifyError && (
              <div className="p-3 rounded-xl border border-red-500/40 bg-red-500/10 text-xs text-red-400">
                {verifyError}
              </div>
            )}

            {certs.length > 0 && (
              <div className="overflow-x-auto">
                <table className="w-full text-xs text-left">
                  <thead className="text-[var(--text-secondary)] border-b border-[var(--border-color)]">
                    <tr>
                      <th className="py-2 pr-3">Certificate ID</th>
                      <th className="py-2 pr-3">Student</th>
                      <th className="py-2 pr-3">Program / Title</th>
                      <th className="py-2 pr-3">Verification Code</th>
                      <th className="py-2 pr-3">Status</th>
                      <th className="py-2">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[var(--border-color)]">
                    {certs.map((c) => (
                      <tr key={c.id}>
                        <td className="py-2 pr-3 font-mono font-semibold">{c.certificateNumber}</td>
                        <td className="py-2 pr-3">{c.studentName}</td>
                        <td className="py-2 pr-3 max-w-xs truncate">{c.title}</td>
                        <td className="py-2 pr-3 font-mono text-[#06B6D4]">{c.verificationCode}</td>
                        <td className="py-2 pr-3">
                          <span className={c.isValid ? "text-[#10B981] font-semibold" : "text-red-400 font-semibold"}>
                            {c.isValid ? "Valid" : "Revoked"}
                          </span>
                        </td>
                        <td className="py-2 flex items-center gap-2">
                          <button
                            type="button"
                            onClick={async () => {
                              await apiFetch(`/api/admin/certificates/${c.id}/toggle-valid`, { method: "PATCH" });
                              showToast("Certificate status updated.", "success");
                              load();
                            }}
                            className="text-[#7C3AED] hover:underline"
                          >
                            {c.isValid ? "Revoke" : "Restore"}
                          </button>
                          <button
                            type="button"
                            onClick={() => apiDownload(`/api/certificates/${c.id}/download`, `${c.certificateNumber}.pdf`)}
                            className="text-[#06B6D4] hover:underline"
                          >
                            PDF
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          {/* Student Internships & Capstone Projects Review */}
          <div className="surface-card rounded-2xl p-6 space-y-4">
            <h2 className="font-semibold text-base flex items-center gap-2">
              <Briefcase className="w-5 h-5 text-[#06B6D4]" /> Student Internships &amp; Capstone Projects ({internships.length})
            </h2>
            {internships.length === 0 ? (
              <p className="text-xs text-[var(--text-secondary)]">No student internship enrollments yet.</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-xs text-left">
                  <thead className="text-[var(--text-secondary)] border-b border-[var(--border-color)]">
                    <tr>
                      <th className="py-2 pr-3">Student</th>
                      <th className="py-2 pr-3">Domain</th>
                      <th className="py-2 pr-3">Duration</th>
                      <th className="py-2 pr-3">Capstone Project</th>
                      <th className="py-2">Status</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-[var(--border-color)]">
                    {internships.map((i) => (
                      <tr key={i.id}>
                        <td className="py-2 pr-3">
                          <div className="font-medium">{i.studentName}</div>
                          <div className="text-[10px] text-[var(--text-secondary)]">{i.studentEmail}</div>
                        </td>
                        <td className="py-2 pr-3">{i.track}</td>
                        <td className="py-2 pr-3">{i.durationMonths}M ({i.durationDays}d)</td>
                        <td className="py-2 pr-3 max-w-xs">
                          {i.projectTitle ? (
                            <div>
                              <span className="font-semibold">{i.projectTitle}</span>
                              {i.projectUrl && (
                                <a href={i.projectUrl} target="_blank" rel="noreferrer" className="ml-1.5 text-[#06B6D4] hover:underline">
                                  Link →
                                </a>
                              )}
                            </div>
                          ) : (
                            <span className="text-[var(--text-secondary)]">Pending submission</span>
                          )}
                        </td>
                        <td className="py-2">
                          <span className={i.status === "Completed" ? "text-[#10B981] font-semibold" : "text-amber-400 font-semibold"}>
                            {i.status}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          {/* Course Management */}
          <div className="surface-card rounded-2xl p-6 space-y-4">
            <h2 className="font-semibold text-base flex items-center gap-2">
              <BookOpen className="w-5 h-5 text-[#7C3AED]" /> Course Management ({courses.length})
            </h2>
            <form
              onSubmit={async (e) => {
                e.preventDefault();
                if (!newCourseCatId || !newCourseTitle.trim()) return;
                await apiFetch("/api/courses", {
                  method: "POST",
                  body: JSON.stringify({
                    skillCategoryId: newCourseCatId,
                    title: newCourseTitle.trim(),
                    summary: newCourseSummary.trim() || "Industry-ready curriculum.",
                    description: newCourseSummary.trim() || "Hands-on course with verified certification.",
                    difficulty: 1,
                    estimatedHours: newCourseHours,
                    passingScore: 70,
                    isPublished: true,
                  }),
                });
                setNewCourseTitle("");
                setNewCourseSummary("");
                showToast("Course created and published!", "success");
                load();
              }}
              className="grid grid-cols-1 sm:grid-cols-5 gap-3"
            >
              <select value={newCourseCatId} onChange={(e) => setNewCourseCatId(e.target.value)} className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs">
                {skillCats.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
              <input value={newCourseTitle} onChange={(e) => setNewCourseTitle(e.target.value)} required placeholder="Course Title" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <input value={newCourseSummary} onChange={(e) => setNewCourseSummary(e.target.value)} placeholder="Short Summary" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <input type="number" min={1} max={200} value={newCourseHours} onChange={(e) => setNewCourseHours(Number(e.target.value))} placeholder="Hours" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <button type="submit" className="inline-flex items-center justify-center gap-1.5 px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold">
                <PlusCircle className="w-3.5 h-3.5" /> Add Course
              </button>
            </form>
            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-3">
              {courses.map((c) => (
                <div key={c.id} className="p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] flex items-center justify-between gap-2 text-xs">
                  <div className="min-w-0">
                    <div className="font-semibold truncate">{c.title}</div>
                    <div className="text-[11px] text-[var(--text-secondary)]">{c.categoryName} • {c.estimatedHours}h</div>
                  </div>
                  <button
                    type="button"
                    onClick={async () => {
                      await apiFetch(`/api/admin/courses/${c.id}`, { method: "DELETE" });
                      showToast("Course removed.", "success");
                      load();
                    }}
                    className="p-1.5 rounded-lg text-red-400 hover:bg-red-500/10 shrink-0"
                    title="Delete Course"
                  >
                    <Trash2 className="w-3.5 h-3.5" />
                  </button>
                </div>
              ))}
            </div>
          </div>

          {/* Assessment Question Builder */}
          <div className="surface-card rounded-2xl p-6 space-y-4">
            <h2 className="font-semibold text-base flex items-center gap-2">
              <Brain className="w-5 h-5 text-[#10B981]" /> Add Assessment Question
            </h2>
            <form
              onSubmit={async (e) => {
                e.preventDefault();
                if (!qAsmtId || !qText.trim() || !qOpt1.trim() || !qOpt2.trim()) return;
                await apiFetch("/api/admin/questions", {
                  method: "POST",
                  body: JSON.stringify({
                    assessmentId: qAsmtId,
                    questionText: qText.trim(),
                    questionType: 0,
                    difficulty: 1,
                    topic: qTopic.trim() || "Core Concepts",
                    explanation: qExp.trim() || "Verified by Admin.",
                    options: [
                      { optionText: qOpt1.trim(), isCorrect: true },
                      { optionText: qOpt2.trim(), isCorrect: false },
                      ...(qOpt3.trim() ? [{ optionText: qOpt3.trim(), isCorrect: false }] : []),
                      ...(qOpt4.trim() ? [{ optionText: qOpt4.trim(), isCorrect: false }] : []),
                    ],
                  }),
                });
                setQText("");
                setQOpt1("");
                setQOpt2("");
                setQOpt3("");
                setQOpt4("");
                setQExp("");
                showToast("Question added to assessment!", "success");
                load();
              }}
              className="space-y-3"
            >
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                <select value={qAsmtId} onChange={(e) => setQAsmtId(e.target.value)} className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs">
                  {assessments.map((a) => <option key={a.id} value={a.id}>{a.title} ({a.skillName})</option>)}
                </select>
                <input value={qTopic} onChange={(e) => setQTopic(e.target.value)} placeholder="Topic (e.g. Indexing)" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
                <input value={qExp} onChange={(e) => setQExp(e.target.value)} placeholder="Answer Explanation" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              </div>
              <input value={qText} onChange={(e) => setQText(e.target.value)} required placeholder="Question text..." className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
              <div className="grid grid-cols-1 sm:grid-cols-5 gap-2">
                <input value={qOpt1} onChange={(e) => setQOpt1(e.target.value)} required placeholder="Correct Option *" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[#10B981]/50 text-xs" />
                <input value={qOpt2} onChange={(e) => setQOpt2(e.target.value)} required placeholder="Wrong Option 2 *" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
                <input value={qOpt3} onChange={(e) => setQOpt3(e.target.value)} placeholder="Wrong Option 3" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
                <input value={qOpt4} onChange={(e) => setQOpt4(e.target.value)} placeholder="Wrong Option 4" className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs" />
                <button type="submit" className="px-4 py-2 rounded-xl bg-[#10B981] hover:bg-emerald-600 text-white text-xs font-semibold">
                  Add Question
                </button>
              </div>
            </form>
          </div>

          <div className="surface-card rounded-2xl p-6 space-y-3">
            <h2 className="font-semibold text-base">Recent Audit Logs</h2>
            <div className="space-y-2 text-xs">
              {overview.recentAuditLogs.map((log, i) => (
                <div key={i} className="p-3 rounded-xl bg-[var(--bg-elevated)] flex justify-between">
                  <span><strong>{log.type}</strong> on {log.title} — {log.subtitle}</span>
                  <span className="text-[var(--text-secondary)]">{new Date(log.timestamp).toLocaleString()}</span>
                </div>
              ))}
            </div>
          </div>
        </div>
      )}
    </DashboardShell>
  );
}
