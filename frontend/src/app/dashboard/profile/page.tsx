"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { useAuth, useToast } from "@/context/Providers";
import { apiFetch } from "@/lib/api";

export default function ProfilePage() {
  const { user, refreshUser } = useAuth();
  const { showToast } = useToast();
  const [fullName, setFullName] = useState(user?.fullName || "");
  const [bio, setBio] = useState(user?.profile?.bio || "");
  const [currentRole, setCurrentRole] = useState(user?.profile?.currentRole || "");
  const [targetRole, setTargetRole] = useState(user?.profile?.targetRole || "");
  const [experienceLevel, setExperienceLevel] = useState(user?.profile?.experienceLevel || "Intermediate");
  const [dailyLearningMinutes, setDailyLearningMinutes] = useState(user?.profile?.dailyLearningMinutes || 60);
  const [githubUrl, setGithubUrl] = useState(user?.profile?.githubUrl || "");
  const [linkedInUrl, setLinkedInUrl] = useState(user?.profile?.linkedInUrl || "");
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!user) return;
    setFullName(user.fullName || "");
    setBio(user.profile?.bio || "");
    setCurrentRole(user.profile?.currentRole || "");
    setTargetRole(user.profile?.targetRole || "");
    setExperienceLevel(user.profile?.experienceLevel || "Intermediate");
    setDailyLearningMinutes(user.profile?.dailyLearningMinutes || 60);
    setGithubUrl(user.profile?.githubUrl || "");
    setLinkedInUrl(user.profile?.linkedInUrl || "");
  }, [user]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    try {
      await apiFetch("/api/users/profile", {
        method: "PUT",
        body: JSON.stringify({
          fullName,
          bio,
          currentRole,
          targetRole,
          experienceLevel,
          dailyLearningMinutes: Number(dailyLearningMinutes),
          githubUrl,
          linkedInUrl,
        }),
      });
      await refreshUser();
      showToast("Profile updated successfully!", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to update profile", "error");
    } finally {
      setSaving(false);
    }
  };

  return (
    <DashboardShell>
      <div className="max-w-2xl space-y-6">
        <div>
          <h1 className="text-2xl font-bold">My Profile</h1>
          <p className="text-sm text-[var(--text-secondary)]">Keep your career goals and daily learning budget updated for better AI roadmaps.</p>
        </div>

        <form onSubmit={handleSave} className="surface-card rounded-2xl p-6 space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-medium mb-1">Full Name</label>
              <input value={fullName} onChange={(e) => setFullName(e.target.value)} required className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            </div>
            <div>
              <label className="block text-xs font-medium mb-1">Experience Level</label>
              <select value={experienceLevel} onChange={(e) => setExperienceLevel(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                <option value="Beginner">Beginner</option>
                <option value="Intermediate">Intermediate</option>
                <option value="Advanced">Advanced</option>
              </select>
            </div>
            <div>
              <label className="block text-xs font-medium mb-1">Current Role</label>
              <input value={currentRole} onChange={(e) => setCurrentRole(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            </div>
            <div>
              <label className="block text-xs font-medium mb-1">Target Role</label>
              <input value={targetRole} onChange={(e) => setTargetRole(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            </div>
            <div>
              <label className="block text-xs font-medium mb-1">Daily Learning Minutes</label>
              <input type="number" min={10} max={600} value={dailyLearningMinutes} onChange={(e) => setDailyLearningMinutes(Number(e.target.value))} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            </div>
            <div>
              <label className="block text-xs font-medium mb-1">GitHub URL</label>
              <input value={githubUrl} onChange={(e) => setGithubUrl(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            </div>
          </div>

          <div>
            <label className="block text-xs font-medium mb-1">LinkedIn URL</label>
            <input value={linkedInUrl} onChange={(e) => setLinkedInUrl(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
          </div>

          <div>
            <label className="block text-xs font-medium mb-1">Bio</label>
            <textarea rows={3} value={bio} onChange={(e) => setBio(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
          </div>

          <button type="submit" disabled={saving} className="px-5 py-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] text-white text-sm font-semibold">
            {saving ? "Saving..." : "Save Profile"}
          </button>
        </form>
      </div>
    </DashboardShell>
  );
}
