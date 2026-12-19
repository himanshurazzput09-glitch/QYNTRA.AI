"use client";

import React, { useEffect, useState } from "react";
import Link from "next/link";
import { DashboardShell } from "@/components/DashboardShell";
import { ErrorState, LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useAuth, useToast } from "@/context/Providers";
import {
  ResponsiveContainer,
  AreaChart,
  Area,
  XAxis,
  YAxis,
  Tooltip,
  BarChart,
  Bar,
  CartesianGrid,
} from "recharts";
import { Award, Brain, Clock, Flame, Sparkles, Target, ArrowRight, BookOpen, Pencil, Compass, Video } from "lucide-react";

interface DashboardData {
  fullName: string;
  targetRole?: string;
  totalAssessments: number;
  averageScore: number;
  skillsCompleted: number;
  learningHours: number;
  learningStreak: number;
  overallProgress: number;
  skillProgress: { skill: string; score: number; attempts: number }[];
  weeklyActivity: { day: string; minutes: number; assessments: number }[];
  recentActivities: { type: string; title: string; subtitle: string; timestamp: string }[];
  recommendedAssessments: { id: string; title: string; skillName: string; difficulty: string; durationMinutes: number }[];
  recommendedCourses: { id: string; title: string; categoryName: string; difficulty: string; progressPercentage: number }[];
  aiRecommendations: string[];
}

const POPULAR_GOALS = [
  "Data Analyst",
  "Python Developer",
  "AI & Machine Learning Engineer",
  "ASP.NET Full Stack Developer",
  "Frontend / React Developer",
  "Backend Developer",
  "Java Developer",
  "Cloud & DevOps Engineer",
  "Cybersecurity Analyst",
  "UI/UX Designer",
  "Digital Marketing",
  "HR & Management",
];

export default function StudentDashboardPage() {
  const { user, refreshUser } = useAuth();
  const { showToast } = useToast();
  const [data, setData] = useState<DashboardData | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  // Goal Onboarding / Personalization Modal State
  const [showGoalModal, setShowGoalModal] = useState(false);
  const [chosenGoal, setChosenGoal] = useState("");
  const [experienceLevel, setExperienceLevel] = useState("Beginner");
  const [dailyMinutes, setDailyMinutes] = useState(45);
  const [savingGoal, setSavingGoal] = useState(false);

  const load = () => {
    setLoading(true);
    setError("");
    apiFetch<DashboardData>("/api/dashboard/student")
      .then((res) => {
        setData(res);
        if (!res.targetRole) {
          setShowGoalModal(true);
        } else {
          setChosenGoal(res.targetRole);
        }
      })
      .catch((e) => setError(e.message))
      .finally(() => setLoading(false));
  };

  useEffect(() => {
    load();
  }, []);

  const saveGoal = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!chosenGoal.trim()) return;
    setSavingGoal(true);
    try {
      await apiFetch("/api/users/profile", {
        method: "PUT",
        body: JSON.stringify({
          fullName: user?.fullName || data?.fullName || "Learner",
          bio: user?.profile?.bio || "",
          currentRole: user?.profile?.currentRole || "Learner",
          targetRole: chosenGoal.trim(),
          experienceLevel,
          dailyLearningMinutes: dailyMinutes,
          githubUrl: user?.profile?.githubUrl || "",
          linkedInUrl: user?.profile?.linkedInUrl || "",
        }),
      });
      await refreshUser();
      setShowGoalModal(false);
      showToast(`Workspace personalized for ${chosenGoal.trim()}!`, "success");
      load();
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to save goal", "error");
    } finally {
      setSavingGoal(false);
    }
  };

  return (
    <DashboardShell>
      {loading ? (
        <LoadingSkeleton rows={4} />
      ) : error || !data ? (
        <ErrorState message={error || "Failed to load dashboard"} onRetry={load} />
      ) : (
        <div className="space-y-6">
          {/* Welcome Banner */}
          <div className="surface-card rounded-2xl p-6 flex flex-col md:flex-row md:items-center justify-between gap-4 bg-gradient-to-r from-[#7C3AED]/15 via-transparent to-[#06B6D4]/10 border-[#7C3AED]/30">
            <div>
              <h1 className="text-2xl font-bold">Welcome back, {data.fullName}</h1>
              <div className="text-sm text-[var(--text-secondary)] mt-1 flex flex-wrap items-center gap-2">
                <span>
                  Target Goal:{" "}
                  <span className="text-[#06B6D4] font-semibold">
                    {data.targetRole || "Not selected yet"}
                  </span>
                </span>
                <button
                  onClick={() => {
                    setChosenGoal(data.targetRole || "");
                    setShowGoalModal(true);
                  }}
                  className="inline-flex items-center gap-1 text-xs px-2 py-0.5 rounded-lg border border-[var(--border-color)] hover:border-[#7C3AED] text-[var(--text-primary)]"
                >
                  <Pencil className="w-3 h-3" /> Change Goal
                </button>
                <span>• Overall Progress: {data.overallProgress}%</span>
              </div>
            </div>
            <div className="flex flex-wrap gap-2 shrink-0">
              <Link
                href="/dashboard/interview"
                className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl border border-[#06B6D4]/40 bg-[#06B6D4]/10 text-[#06B6D4] text-sm font-semibold hover:bg-[#06B6D4]/20"
              >
                <Video className="w-4 h-4" />
                AI Interview
              </Link>
              <Link
                href="/dashboard/assessments"
                className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#6D28D9] hover:opacity-95 text-white text-sm font-semibold shadow-md shadow-[#7C3AED]/20"
              >
                Start AI Assessment
                <ArrowRight className="w-4 h-4" />
              </Link>
            </div>
          </div>

          {/* KPI Cards */}
          <div className="grid grid-cols-2 lg:grid-cols-5 gap-4">
            {[
              { label: "Total Assessments", val: data.totalAssessments, icon: Brain, color: "text-[#7C3AED]" },
              { label: "Average Score", val: `${data.averageScore}%`, icon: Target, color: "text-[#06B6D4]" },
              { label: "Skills Completed", val: data.skillsCompleted, icon: Award, color: "text-[#10B981]" },
              { label: "Learning Hours", val: `${data.learningHours}h`, icon: Clock, color: "text-[#06B6D4]" },
              { label: "Learning Streak", val: `${data.learningStreak}d`, icon: Flame, color: "text-[#F59E0B]" },
            ].map((k) => (
              <div key={k.label} className="surface-card rounded-2xl p-4">
                <div className="flex items-center justify-between text-xs text-[var(--text-secondary)]">
                  <span>{k.label}</span>
                  <k.icon className={`w-4 h-4 ${k.color}`} />
                </div>
                <div className="text-2xl font-bold mt-2">{k.val}</div>
              </div>
            ))}
          </div>

          {/* Charts */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <div className="surface-card rounded-2xl p-6">
              <h2 className="font-semibold text-base mb-4">Weekly Learning Activity (Minutes)</h2>
              <div className="h-60">
                <ResponsiveContainer width="100%" height="100%">
                  <AreaChart data={data.weeklyActivity}>
                    <CartesianGrid strokeDasharray="3 3" stroke="rgba(148,163,184,0.15)" />
                    <XAxis dataKey="day" stroke="#9CA3AF" fontSize={12} />
                    <YAxis stroke="#9CA3AF" fontSize={12} />
                    <Tooltip contentStyle={{ backgroundColor: "#111827", borderColor: "#374151", borderRadius: 12 }} />
                    <Area type="monotone" dataKey="minutes" stroke="#06B6D4" fill="#06B6D4" fillOpacity={0.2} />
                  </AreaChart>
                </ResponsiveContainer>
              </div>
            </div>

            <div className="surface-card rounded-2xl p-6">
              <h2 className="font-semibold text-base mb-4">Skill Progress (%)</h2>
              <div className="h-60">
                {data.skillProgress.length === 0 ? (
                  <div className="h-full flex flex-col items-center justify-center text-sm text-[var(--text-secondary)] gap-2">
                    <span>No skill assessments completed yet.</span>
                    <Link href="/dashboard/assessments" className="text-xs text-[#06B6D4] font-semibold hover:underline">
                      Take your first {data.targetRole || "skill"} test →
                    </Link>
                  </div>
                ) : (
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={data.skillProgress}>
                      <CartesianGrid strokeDasharray="3 3" stroke="rgba(148,163,184,0.15)" />
                      <XAxis dataKey="skill" stroke="#9CA3AF" fontSize={12} />
                      <YAxis domain={[0, 100]} stroke="#9CA3AF" fontSize={12} />
                      <Tooltip contentStyle={{ backgroundColor: "#111827", borderColor: "#374151", borderRadius: 12 }} />
                      <Bar dataKey="score" fill="#7C3AED" radius={[8, 8, 0, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                )}
              </div>
            </div>
          </div>

          {/* AI Recommendations + Recommended Courses */}
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <div className="surface-card rounded-2xl p-6 space-y-4">
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-2 font-semibold">
                  <Sparkles className="w-4 h-4 text-[#7C3AED]" />
                  <span>AI Recommendations</span>
                </div>
                <Link href="/dashboard/roadmap" className="inline-flex items-center gap-1 text-xs text-[#06B6D4] hover:underline">
                  <Compass className="w-3.5 h-3.5" /> Open Roadmap
                </Link>
              </div>
              <ul className="space-y-2.5 text-sm text-[var(--text-secondary)]">
                {data.aiRecommendations.map((r, i) => (
                  <li key={i} className="p-3 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)]">
                    {r}
                  </li>
                ))}
              </ul>
            </div>

            <div className="surface-card rounded-2xl p-6 space-y-4">
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-2 font-semibold">
                  <BookOpen className="w-4 h-4 text-[#06B6D4]" />
                  <span>Recommended Courses</span>
                </div>
                <Link href="/dashboard/courses" className="text-xs text-[#06B6D4] hover:underline">
                  View all
                </Link>
              </div>
              <div className="space-y-3">
                {data.recommendedCourses.map((c) => (
                  <Link
                    key={c.id}
                    href="/dashboard/courses"
                    className="block p-3.5 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)] hover:border-[#7C3AED]/40 transition-colors"
                  >
                    <div className="flex justify-between items-center">
                      <span className="font-medium text-sm">{c.title}</span>
                      <span className="text-xs text-[#06B6D4]">{c.progressPercentage}%</span>
                    </div>
                    <div className="text-xs text-[var(--text-secondary)] mt-1">
                      {c.categoryName} • {c.difficulty}
                    </div>
                  </Link>
                ))}
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Personalize Career & Skill Goal Modal */}
      {showGoalModal && (
        <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="surface-card rounded-2xl max-w-xl w-full p-6 sm:p-8 space-y-5 shadow-2xl border-[#7C3AED]/40">
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="inline-flex items-center gap-1.5 text-xs font-semibold text-[#06B6D4] uppercase tracking-wider">
                  <Sparkles className="w-3.5 h-3.5" /> Personalize Your AI Workspace
                </div>
                <h2 className="text-xl font-bold mt-1">
                  Hi {data?.fullName || user?.fullName}, what skill or career are you targeting?
                </h2>
                <p className="text-xs text-[var(--text-secondary)] mt-1">
                  QYNTRA AI will tailor your assessments, learning roadmap, and mock interviews around your selection.
                </p>
              </div>
            </div>

            <form onSubmit={saveGoal} className="space-y-4">
              <div className="flex flex-wrap gap-2">
                {POPULAR_GOALS.map((g) => (
                  <button
                    key={g}
                    type="button"
                    onClick={() => setChosenGoal(g)}
                    className={`px-3 py-1.5 rounded-xl text-xs font-medium border transition-colors ${
                      chosenGoal === g
                        ? "border-[#7C3AED] bg-[#7C3AED] text-white"
                        : "border-[var(--border-color)] hover:border-[#06B6D4]/50"
                    }`}
                  >
                    {g}
                  </button>
                ))}
              </div>

              <div>
                <label className="block text-xs font-medium mb-1">Or type your custom target role / skill</label>
                <input
                  required
                  value={chosenGoal}
                  onChange={(e) => setChosenGoal(e.target.value)}
                  placeholder="e.g. Data Analyst, Python Developer, Power BI, AI Engineer..."
                  className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-medium mb-1">Current Level</label>
                  <select value={experienceLevel} onChange={(e) => setExperienceLevel(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                    <option value="Beginner">Beginner</option>
                    <option value="Intermediate">Intermediate</option>
                    <option value="Advanced">Advanced</option>
                  </select>
                </div>
                <div>
                  <label className="block text-xs font-medium mb-1">Daily Study Time</label>
                  <select value={dailyMinutes} onChange={(e) => setDailyMinutes(Number(e.target.value))} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                    <option value={30}>30 mins / day</option>
                    <option value={45}>45 mins / day</option>
                    <option value={60}>60 mins / day</option>
                    <option value={90}>90 mins / day</option>
                  </select>
                </div>
              </div>

              <div className="flex justify-end gap-2 pt-2">
                {data?.targetRole && (
                  <button
                    type="button"
                    onClick={() => setShowGoalModal(false)}
                    className="px-4 py-2.5 rounded-xl border border-[var(--border-color)] text-xs font-semibold"
                  >
                    Cancel
                  </button>
                )}
                <button
                  type="submit"
                  disabled={savingGoal || !chosenGoal.trim()}
                  className="px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-sm font-semibold shadow-md"
                >
                  {savingGoal ? "Saving..." : "Save & Personalize"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </DashboardShell>
  );
}
