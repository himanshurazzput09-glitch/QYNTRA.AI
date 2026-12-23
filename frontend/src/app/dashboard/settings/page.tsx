"use client";

import React, { useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { useToast } from "@/context/Providers";
import { apiFetch } from "@/lib/api";

export default function SettingsPage() {
  const { showToast } = useToast();
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [saving, setSaving] = useState(false);

  const handlePasswordChange = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      await apiFetch("/api/auth/change-password", {
        method: "POST",
        body: JSON.stringify({ currentPassword, newPassword }),
      });
      showToast("Password changed successfully.", "success");
      setCurrentPassword("");
      setNewPassword("");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to change password", "error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <DashboardShell>
      <div className="max-w-xl space-y-6">
        <h1 className="text-2xl font-bold">Account Settings</h1>

        <form onSubmit={handlePasswordChange} className="surface-card rounded-2xl p-6 space-y-4">
          <h2 className="font-semibold text-base">Change Password</h2>
          <div>
            <label className="block text-xs font-medium mb-1">Current Password</label>
            <input type="password" required value={currentPassword} onChange={(e) => setCurrentPassword(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
          </div>
          <div>
            <label className="block text-xs font-medium mb-1">New Password</label>
            <input type="password" required minLength={8} value={newPassword} onChange={(e) => setNewPassword(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
          </div>
          <button type="submit" disabled={saving} className="px-5 py-2.5 rounded-xl bg-[#7C3AED] text-white text-sm font-semibold">
            {saving ? "Updating..." : "Update Password"}
          </button>
        </form>
      </div>
    </DashboardShell>
  );
}
