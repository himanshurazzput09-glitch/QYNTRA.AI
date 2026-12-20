"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { EmptyState, LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useAuth, useToast } from "@/context/Providers";
import { Compass, Sparkles } from "lucide-react";

interface RoadmapItem {
  id: string;
  title: string;
  topics: string[];
  subtopics: string[];
  estimatedDurationHours: number;
  difficulty: string;
  status: string;
  practiceQuestions: string[];
  resources: string[];
}

interface Roadmap {
  id: string;
  careerGoal: string;
  currentLevel: string;
  dailyMinutes: number;
  summary: string;
  estimatedWeeks: number;
  completionPercentage: number;
  items: RoadmapItem[];
}

const careerGoals = [
  "ASP.NET Full Stack Developer",
  "Python Developer",
  "AI & Machine Learning Engineer",
  "Generative AI & LLM Engineer",
  "Data Analyst",
  "Power BI & Business Intelligence",
  "Cloud & DevOps Engineer",
  "Cybersecurity Analyst",
  "Frontend Developer",
  "Backend Developer",
  "React Developer",
  "Java Developer",
  "Mobile App Developer (Flutter)",
  "QA Automation Engineer",
  "UI/UX Product Designer",
  "Digital Marketing & SEO Specialist",
  "HR & Talent Acquisition",
  "Financial Analyst",
  "Business Analyst",
];

export default function RoadmapPage() {
  const { user } = useAuth();
  const { showToast } = useToast();
  const [roadmaps, setRoadmaps] = useState<Roadmap[]>([]);
  const [careerGoal, setCareerGoal] = useState(careerGoals[0]);
  const [currentLevel, setCurrentLevel] = useState(2);
  const [dailyMinutes, setDailyMinutes] = useState(60);
  const [loading, setLoading] = useState(true);
  const [generating, setGenerating] = useState(false);

  useEffect(() => {
    const target = user?.profile?.targetRole?.toLowerCase();
    if (!target) return;
    const match = careerGoals.find(
      (g) => g.toLowerCase() === target || g.toLowerCase().includes(target) || target.includes(g.toLowerCase().split(" ")[0])
    );
    if (match) setCareerGoal(match);
    if (user?.profile?.dailyLearningMinutes) setDailyMinutes(user.profile.dailyLearningMinutes);
  }, [user]);

  const load = () => {
    apiFetch<Roadmap[]>("/api/roadmaps")
      .then(setRoadmaps)
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(); }, []);

  const generate = async () => {
    setGenerating(true);
    try {
      const r = await apiFetch<Roadmap>("/api/roadmaps/generate", {
        method: "POST",
        body: JSON.stringify({ careerGoal, currentLevel, dailyMinutes, learningPreference: "Hands-on Projects & Practice" }),
      });
      setRoadmaps((prev) => [r, ...prev]);
      showToast("Personalized AI roadmap generated!", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to generate roadmap", "error");
    } finally {
      setGenerating(false);
    }
  };

  const updateStatus = async (itemId: string, status: number) => {
    try {
      await apiFetch(`/api/roadmaps/items/${itemId}/status`, {
        method: "PATCH",
        body: JSON.stringify({ status }),
      });
      load();
      showToast("Progress updated.", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Update failed", "error");
    }
  };

  const active = roadmaps[0];

  return (
    <DashboardShell>
      <div className="space-y-6">
        <div className="surface-card rounded-2xl p-6 space-y-4">
          <div className="flex items-center gap-2 font-semibold text-lg">
            <Compass className="w-5 h-5 text-[#7C3AED]" />
            <span>AI Personalized Learning Roadmap</span>
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-4 gap-3 items-end">
            <div>
              <label className="block text-xs font-medium text-[var(--text-secondary)] mb-1">Career Goal</label>
              <select value={careerGoal} onChange={(e) => setCareerGoal(e.target.value)} className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                {careerGoals.map((g) => <option key={g} value={g}>{g}</option>)}
              </select>
            </div>
            <div>
              <label className="block text-xs font-medium text-[var(--text-secondary)] mb-1">Current Level</label>
              <select value={currentLevel} onChange={(e) => setCurrentLevel(Number(e.target.value))} className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                <option value={1}>Beginner</option>
                <option value={2}>Intermediate</option>
                <option value={3}>Advanced</option>
              </select>
            </div>
            <div>
              <label className="block text-xs font-medium text-[var(--text-secondary)] mb-1">Daily Minutes</label>
              <input type="number" min={15} max={480} value={dailyMinutes} onChange={(e) => setDailyMinutes(Number(e.target.value))} className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" placeholder="Mins/day" />
            </div>
            <button disabled={generating} onClick={generate} className="inline-flex items-center justify-center gap-2 px-4 py-2.5 rounded-xl bg-[#7C3AED] text-white text-sm font-semibold whitespace-nowrap">
              <Sparkles className="w-4 h-4" /> {generating ? "Generating..." : "Generate Roadmap"}
            </button>
          </div>
        </div>

        {loading ? (
          <LoadingSkeleton rows={3} />
        ) : !active ? (
          <EmptyState title="No Roadmap Yet" description="Select your career goal above and click Generate Roadmap." />
        ) : (
          <div className="space-y-4">
            <div className="surface-card rounded-2xl p-6">
              <div className="flex flex-wrap justify-between items-center gap-2">
                <div>
                  <h2 className="text-xl font-bold">{active.careerGoal}</h2>
                  <p className="text-sm text-[var(--text-secondary)] mt-1">{active.summary}</p>
                </div>
                <span className="text-lg font-bold text-[#10B981]">{active.completionPercentage}% Complete</span>
              </div>
            </div>

            <div className="space-y-3">
              {active.items.map((item, idx) => (
                <div key={item.id} className="surface-card rounded-2xl p-5 space-y-3">
                  <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                    <div>
                      <span className="text-xs font-mono text-[#06B6D4]">MODULE {idx + 1} • {item.estimatedDurationHours}h • {item.difficulty}</span>
                      <h3 className="font-semibold text-base">{item.title}</h3>
                    </div>
                    <select
                      value={item.status === "Completed" ? 3 : item.status === "InProgress" ? 2 : 1}
                      onChange={(e) => updateStatus(item.id, Number(e.target.value))}
                      className="px-3 py-1.5 rounded-lg bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs font-semibold"
                    >
                      <option value={1}>Not Started</option>
                      <option value={2}>In Progress</option>
                      <option value={3}>Completed</option>
                    </select>
                  </div>
                  <div className="flex flex-wrap gap-1.5">
                    {item.topics.map((t) => (
                      <span key={t} className="px-2.5 py-1 rounded-lg bg-[var(--bg-elevated)] text-xs font-medium">{t}</span>
                    ))}
                  </div>
                  {item.subtopics.length > 0 && (
                    <div className="text-xs text-[var(--text-secondary)]">
                      <strong>Subtopics:</strong> {item.subtopics.join(" • ")}
                    </div>
                  )}
                  {item.practiceQuestions.length > 0 && (
                    <div className="text-xs text-[#7C3AED]">
                      <strong>Hands-on Task:</strong> {item.practiceQuestions[0]}
                    </div>
                  )}
                  <div className="text-xs text-[var(--text-secondary)]">
                    <strong>Resources:</strong> {item.resources.join(" • ")}
                  </div>
                </div>
              ))}
            </div>
          </div>
        )}
      </div>
    </DashboardShell>
  );
}
