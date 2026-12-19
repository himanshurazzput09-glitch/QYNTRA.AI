"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import { Play, Send, CheckCircle2, XCircle } from "lucide-react";

interface CodingProblem {
  id: string;
  skillName: string;
  title: string;
  description: string;
  difficulty: string;
  constraints: string;
  examplesJson: string;
  starterCodeJson: string;
  timeLimitMs: number;
}

interface RunResult {
  status: string;
  passedTestCases: number;
  totalTestCases: number;
  executionTimeMs: number;
  errorMessage?: string;
  testCases: { index: number; input: string; expectedOutput: string; actualOutput: string; passed: boolean; error?: string }[];
}

export default function CodingPage() {
  const { showToast } = useToast();
  const [problems, setProblems] = useState<CodingProblem[]>([]);
  const [active, setActive] = useState<CodingProblem | null>(null);
  const [language, setLanguage] = useState<"javascript" | "python" | "csharp">("javascript");
  const [code, setCode] = useState("");
  const [running, setRunning] = useState(false);
  const [result, setResult] = useState<RunResult | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    apiFetch<CodingProblem[]>("/api/coding/problems")
      .then((list) => {
        setProblems(list);
        if (list[0]) {
          selectProblem(list[0], "javascript");
        }
      })
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  }, [showToast]);

  const selectProblem = (p: CodingProblem, lang: "javascript" | "python" | "csharp") => {
    setActive(p);
    setResult(null);
    try {
      const starter = JSON.parse(p.starterCodeJson) as Record<string, string>;
      setCode(starter[lang] || "// Write your solution here");
    } catch {
      setCode("// Write your solution here");
    }
  };

  const handleLangChange = (lang: "javascript" | "python" | "csharp") => {
    setLanguage(lang);
    if (active) selectProblem(active, lang);
  };

  const execute = async (isSubmit: boolean) => {
    if (!active) return;
    setRunning(true);
    try {
      const res = await apiFetch<RunResult>("/api/coding/run", {
        method: "POST",
        body: JSON.stringify({ problemId: active.id, language, sourceCode: code, isSubmit }),
      });
      setResult(res);
      showToast(
        `${res.status}: ${res.passedTestCases}/${res.totalTestCases} test cases passed`,
        res.status === "Accepted" ? "success" : "warning"
      );
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Execution failed", "error");
    } finally {
      setRunning(false);
    }
  };

  return (
    <DashboardShell>
      {loading ? (
        <LoadingSkeleton rows={4} />
      ) : (
        <div className="space-y-6">
          <div className="flex flex-wrap gap-2">
            {problems.map((p) => (
              <button
                key={p.id}
                onClick={() => selectProblem(p, language)}
                className={`px-4 py-2 rounded-xl text-sm font-medium border transition-colors ${
                  active?.id === p.id
                    ? "border-[#7C3AED] bg-[#7C3AED]/15 text-[#7C3AED]"
                    : "surface-card hover:border-[#06B6D4]/40"
                }`}
              >
                {p.title} <span className="text-xs opacity-70">({p.difficulty})</span>
              </button>
            ))}
          </div>

          {active && (
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
              <div className="surface-card rounded-2xl p-6 space-y-4">
                <div className="flex items-center justify-between">
                  <h1 className="text-xl font-bold">{active.title}</h1>
                  <span className="text-xs px-2.5 py-1 rounded-full bg-[#06B6D4]/15 text-[#06B6D4] font-medium">
                    {active.difficulty}
                  </span>
                </div>
                <p className="text-sm text-[var(--text-secondary)] leading-relaxed">{active.description}</p>
                <div>
                  <h3 className="text-xs font-semibold uppercase text-[var(--text-secondary)] mb-1">Constraints</h3>
                  <pre className="text-xs p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] whitespace-pre-wrap">{active.constraints}</pre>
                </div>
              </div>

              <div className="space-y-4">
                <div className="surface-card rounded-2xl p-4 space-y-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <select
                      value={language}
                      onChange={(e) => handleLangChange(e.target.value as "javascript" | "python" | "csharp")}
                      className="px-3 py-1.5 rounded-lg bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
                    >
                      <option value="javascript">JavaScript (Node)</option>
                      <option value="python">Python</option>
                      <option value="csharp">C# (.NET 10)</option>
                    </select>

                    <div className="flex gap-2">
                      <button
                        disabled={running}
                        onClick={() => execute(false)}
                        className="inline-flex items-center gap-1.5 px-3.5 py-1.5 rounded-lg border border-[var(--border-color)] text-sm font-medium hover:bg-[var(--bg-elevated)]"
                      >
                        <Play className="w-3.5 h-3.5" /> Run
                      </button>
                      <button
                        disabled={running}
                        onClick={() => execute(true)}
                        className="inline-flex items-center gap-1.5 px-4 py-1.5 rounded-lg bg-[#10B981] hover:bg-emerald-600 text-white text-sm font-semibold"
                      >
                        <Send className="w-3.5 h-3.5" /> {running ? "Running..." : "Submit"}
                      </button>
                    </div>
                  </div>

                  <textarea
                    rows={14}
                    value={code}
                    onChange={(e) => setCode(e.target.value)}
                    spellCheck={false}
                    className="w-full p-3 rounded-xl bg-[#0B1020] text-[#F9FAFB] font-mono text-xs border border-[var(--border-color)] focus:outline-none focus:border-[#7C3AED]"
                  />
                </div>

                {result && (
                  <div className="surface-card rounded-2xl p-4 space-y-3">
                    <div className="flex items-center justify-between">
                      <span className={`font-semibold text-sm ${result.status === "Accepted" ? "text-[#10B981]" : "text-[#F59E0B]"}`}>
                        {result.status} ({result.passedTestCases}/{result.totalTestCases} passed)
                      </span>
                      <span className="text-xs text-[var(--text-secondary)]">{result.executionTimeMs} ms</span>
                    </div>
                    {result.errorMessage && <pre className="text-xs text-red-400 whitespace-pre-wrap">{result.errorMessage}</pre>}
                    <div className="space-y-2">
                      {result.testCases.map((tc) => (
                        <div key={tc.index} className="p-2.5 rounded-lg bg-[var(--bg-elevated)] text-xs flex items-center justify-between">
                          <span>Case #{tc.index}: Expected <code className="text-[#06B6D4]">{tc.expectedOutput}</code> • Got <code>{tc.actualOutput || tc.error}</code></span>
                          {tc.passed ? <CheckCircle2 className="w-4 h-4 text-[#10B981]" /> : <XCircle className="w-4 h-4 text-red-400" />}
                        </div>
                      ))}
                    </div>
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      )}
    </DashboardShell>
  );
}
