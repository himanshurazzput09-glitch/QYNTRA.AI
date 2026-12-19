"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { ErrorState, LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useAuth, useToast } from "@/context/Providers";
import { Shield, Users, Brain, BookOpen, Award } from "lucide-react";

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

export default function AdminPage() {
  const { user, refreshUser } = useAuth();
  const { showToast } = useToast();
  const [overview, setOverview] = useState<AdminOverview | null>(null);
  const [users, setUsers] = useState<AdminUser[]>([]);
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
    ])
      .then(([ov, us, cats]) => {
        setOverview(ov);
        setUsers(us);
        setInterviewCats(cats);
        if (cats[0] && !newRoleCatId) setNewRoleCatId(cats[0].id);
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
