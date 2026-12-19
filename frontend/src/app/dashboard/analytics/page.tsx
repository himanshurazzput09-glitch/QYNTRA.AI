"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import { ResponsiveContainer, BarChart, Bar, XAxis, YAxis, Tooltip, CartesianGrid } from "recharts";
import { Sparkles } from "lucide-react";

interface AnalyticsData {
  overallSkillScore: number;
  learningStreak: number;
  totalHoursSpent: number;
  assessmentsCompleted: number;
  codingProblemsSolved: number;
  interviewsCompleted: number;
  skillComparison: { skill: string; score: number }[];
  topicPerformance: { topic: string; percentage: number }[];
  latestAIReport?: {
    currentLevel: string;
    progressSummary: string;
    strengths: string[];
    weaknesses: string[];
    recommendations: string[];
    nextRecommendedAction: string;
  };
}

export default function AnalyticsPage() {
  const { showToast } = useToast();
  const [data, setData] = useState<AnalyticsData | null>(null);
  const [loading, setLoading] = useState(true);
  const [generating, setGenerating] = useState(false);

  const load = () => {
    apiFetch<AnalyticsData>("/api/analytics/overview")
      .then(setData)
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(); }, []);

  const generateReport = async () => {
    setGenerating(true);
    try {
      await apiFetch("/api/analytics/ai-report", { method: "POST" });
      showToast("AI Performance Report generated!", "success");
      load();
    } catch (e) {
      showToast(e instanceof Error ? e.message : "Failed to generate report", "error");
    } finally {
      setGenerating(false);
    }
  };

  return (
    <DashboardShell>
      {loading || !data ? (
        <LoadingSkeleton rows={4} />
      ) : (
        <div className="space-y-6">
          <div className="flex flex-wrap items-center justify-between gap-4">
            <h1 className="text-2xl font-bold">AI Performance Analytics</h1>
            <button
              disabled={generating}
              onClick={generateReport}
              className="inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-sm font-semibold"
            >
              <Sparkles className="w-4 h-4" />
              {generating ? "Analyzing..." : "Generate AI Report"}
            </button>
          </div>

          <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
            {[
              { label: "Overall Skill Score", val: `${data.overallSkillScore}%` },
              { label: "Assessments Done", val: data.assessmentsCompleted },
              { label: "Coding Solved", val: data.codingProblemsSolved },
              { label: "Interviews Done", val: data.interviewsCompleted },
            ].map((k) => (
              <div key={k.label} className="surface-card rounded-2xl p-4">
                <div className="text-xs text-[var(--text-secondary)]">{k.label}</div>
                <div className="text-2xl font-bold mt-1">{k.val}</div>
              </div>
            ))}
          </div>

          <div className="surface-card rounded-2xl p-6">
            <h2 className="font-semibold mb-4">Topic Performance (%)</h2>
            <div className="h-64">
              {data.topicPerformance.length === 0 ? (
                <div className="h-full flex items-center justify-center text-sm text-[var(--text-secondary)]">
                  Complete assessments to see topic-level analytics.
                </div>
              ) : (
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={data.topicPerformance}>
                    <CartesianGrid strokeDasharray="3 3" stroke="rgba(148,163,184,0.15)" />
                    <XAxis dataKey="topic" stroke="#9CA3AF" fontSize={12} />
                    <YAxis domain={[0, 100]} stroke="#9CA3AF" fontSize={12} />
                    <Tooltip contentStyle={{ backgroundColor: "#111827", borderColor: "#374151", borderRadius: 12 }} />
                    <Bar dataKey="percentage" fill="#06B6D4" radius={[8, 8, 0, 0]} />
                  </BarChart>
                </ResponsiveContainer>
              )}
            </div>
          </div>

          {data.latestAIReport && (
            <div className="surface-card rounded-2xl p-6 space-y-4 border-[#7C3AED]/30">
              <div className="flex justify-between items-center">
                <h2 className="font-bold text-lg">Latest AI Performance Report</h2>
                <span className="text-xs px-2.5 py-1 rounded-full bg-[#7C3AED]/15 text-[#7C3AED] font-semibold">
                  Level: {data.latestAIReport.currentLevel}
                </span>
              </div>
              <p className="text-sm text-[var(--text-secondary)]">{data.latestAIReport.progressSummary}</p>
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-sm">
                <div>
                  <h3 className="font-semibold text-[#10B981] mb-1">Strengths</h3>
                  <ul className="space-y-1 text-[var(--text-secondary)]">
                    {data.latestAIReport.strengths.map((s, i) => <li key={i}>• {s}</li>)}
                  </ul>
                </div>
                <div>
                  <h3 className="font-semibold text-[#F59E0B] mb-1">Focus Areas</h3>
                  <ul className="space-y-1 text-[var(--text-secondary)]">
                    {data.latestAIReport.weaknesses.map((w, i) => <li key={i}>• {w}</li>)}
                  </ul>
                </div>
              </div>
              <div className="p-3 rounded-xl bg-[var(--bg-elevated)] text-xs">
                <strong className="text-[#06B6D4]">Next Recommended Action:</strong> {data.latestAIReport.nextRecommendedAction}
              </div>
            </div>
          )}
        </div>
      )}
    </DashboardShell>
  );
}
