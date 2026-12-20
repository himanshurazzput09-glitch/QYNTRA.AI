"use client";

import React, { useEffect, useMemo, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import {
  Play,
  Send,
  CheckCircle2,
  XCircle,
  Sparkles,
  Shuffle,
  Search,
  RotateCcw,
  Code2,
  History,
  Clock,
  Layers,
} from "lucide-react";

interface CodingProblem {
  id: string;
  skillId: string;
  skillName: string;
  title: string;
  description: string;
  difficulty: string;
  constraints: string;
  examplesJson: string;
  starterCodeJson: string;
  timeLimitMs: number;
  memoryLimitMb?: number;
}

interface SkillItem {
  id: string;
  name: string;
  categoryName?: string;
}

interface SubmissionItem {
  id: string;
  language: string;
  status: string;
  passedTestCases: number;
  totalTestCases: number;
  executionTimeMs: number;
  createdAt: string;
}

interface RunResult {
  status: string;
  passedTestCases: number;
  totalTestCases: number;
  executionTimeMs: number;
  errorMessage?: string;
  testCases: {
    index: number;
    input: string;
    expectedOutput: string;
    actualOutput: string;
    passed: boolean;
    error?: string;
  }[];
}

export default function CodingPage() {
  const { showToast } = useToast();
  const [problems, setProblems] = useState<CodingProblem[]>([]);
  const [skills, setSkills] = useState<SkillItem[]>([]);
  const [active, setActive] = useState<CodingProblem | null>(null);
  const [language, setLanguage] = useState<"javascript" | "python" | "csharp">("javascript");
  const [code, setCode] = useState("");
  const [running, setRunning] = useState(false);
  const [generating, setGenerating] = useState(false);

  const [selectedSkill, setSelectedSkill] = useState("All");
  const [selectedDiffFilter, setSelectedDiffFilter] = useState("All");
  const [searchQuery, setSearchQuery] = useState("");

  const [genTopic, setGenTopic] = useState("Python");
  const [genDifficulty, setGenDifficulty] = useState("Intermediate");

  const [leftTab, setLeftTab] = useState<"problem" | "submissions">("problem");
  const [submissions, setSubmissions] = useState<SubmissionItem[]>([]);
  const [loadingSubs, setLoadingSubs] = useState(false);

  const [result, setResult] = useState<RunResult | null>(null);
  const [loading, setLoading] = useState(true);

  const getStarter = (p: CodingProblem, lang: "javascript" | "python" | "csharp") => {
    try {
      const starter = JSON.parse(p.starterCodeJson) as Record<string, string>;
      return starter[lang] || "// Write your solution here";
    } catch {
      return "// Write your solution here";
    }
  };

  const selectProblem = (p: CodingProblem, lang: "javascript" | "python" | "csharp") => {
    setActive(p);
    setResult(null);
    setLeftTab("problem");
    setCode(getStarter(p, lang));
  };

  useEffect(() => {
    Promise.all([
      apiFetch<CodingProblem[]>("/api/coding/problems"),
      apiFetch<SkillItem[]>("/api/skills").catch(() => [] as SkillItem[]),
    ])
      .then(([list, skillList]) => {
        setProblems(list);
        setSkills(skillList);
        if (skillList.length > 0 && !skillList.some((s) => s.name === genTopic)) {
          setGenTopic(skillList[0].name);
        }
        if (list[0]) {
          selectProblem(list[0], "javascript");
        }
      })
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const loadSubmissions = async (problemId: string) => {
    setLoadingSubs(true);
    try {
      const list = await apiFetch<SubmissionItem[]>(`/api/coding/submissions/${problemId}`);
      setSubmissions(list);
    } catch {
      setSubmissions([]);
    } finally {
      setLoadingSubs(false);
    }
  };

  const handleTabChange = (tab: "problem" | "submissions") => {
    setLeftTab(tab);
    if (tab === "submissions" && active) {
      loadSubmissions(active.id);
    }
  };

  const handleLangChange = (lang: "javascript" | "python" | "csharp") => {
    setLanguage(lang);
    if (active) setCode(getStarter(active, lang));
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
      if (isSubmit) {
        loadSubmissions(active.id);
      }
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

  const generateNewProblem = async () => {
    setGenerating(true);
    try {
      const created = await apiFetch<CodingProblem>("/api/coding/generate", {
        method: "POST",
        body: JSON.stringify({ topic: genTopic, difficulty: genDifficulty }),
      });
      setProblems((prev) => [created, ...prev]);
      setSelectedSkill("All");
      setSelectedDiffFilter("All");
      setSearchQuery("");
      selectProblem(created, language);
      showToast(`New ${created.skillName} challenge generated: ${created.title}`, "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to generate new problem", "error");
    } finally {
      setGenerating(false);
    }
  };

  const filteredProblems = useMemo(() => {
    return problems.filter((p) => {
      if (selectedSkill !== "All" && p.skillName !== selectedSkill) return false;
      if (selectedDiffFilter !== "All" && p.difficulty !== selectedDiffFilter) return false;
      if (searchQuery.trim()) {
        const q = searchQuery.toLowerCase();
        return p.title.toLowerCase().includes(q) || p.skillName.toLowerCase().includes(q);
      }
      return true;
    });
  }, [problems, selectedSkill, selectedDiffFilter, searchQuery]);

  const pickRandomProblem = () => {
    const source = filteredProblems.length > 1 ? filteredProblems : problems;
    if (source.length <= 1) return;
    const candidates = source.filter((p) => p.id !== active?.id);
    const picked = candidates[Math.floor(Math.random() * candidates.length)];
    if (picked) selectProblem(picked, language);
  };

  const parsedExamples = useMemo(() => {
    if (!active?.examplesJson) return [];
    try {
      return JSON.parse(active.examplesJson) as { input: string; output: string; explanation?: string }[];
    } catch {
      return [];
    }
  }, [active]);

  const availableProblemSkills = useMemo(() => {
    return Array.from(new Set(problems.map((p) => p.skillName))).sort();
  }, [problems]);

  const generatorTopics = useMemo(() => {
    const defaults = [
      "Python",
      "JavaScript",
      "C#",
      "SQL Server",
      "ASP.NET Core",
      "React.js",
      "Data Structures",
      "Algorithms",
      "Data Analytics",
      "Backend API",
      "System Design",
    ];
    const merged = new Set([...skills.map((s) => s.name), ...defaults]);
    return Array.from(merged);
  }, [skills]);

  return (
    <DashboardShell>
      {loading ? (
        <LoadingSkeleton rows={5} />
      ) : (
        <div className="space-y-5">
          {/* Top Header & AI Skill Challenge Generator */}
          <div className="surface-card rounded-2xl p-5 bg-gradient-to-r from-[#7C3AED]/15 via-transparent to-[#06B6D4]/10 flex flex-col xl:flex-row xl:items-center justify-between gap-4">
            <div>
              <div className="inline-flex items-center gap-1.5 text-xs font-semibold uppercase tracking-wider text-[#06B6D4]">
                <Code2 className="w-3.5 h-3.5" /> Multi-Skill Sandboxed Coding Arena
              </div>
              <h1 className="text-xl sm:text-2xl font-bold mt-0.5">Coding Challenges Across Every Skill</h1>
              <p className="text-xs text-[var(--text-secondary)] mt-0.5">
                Practice Data Structures, Python, C#, JavaScript, SQL-style Analytics, Backend APIs, or generate fresh AI problems on demand.
              </p>
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <select
                aria-label="Challenge Skill"
                value={genTopic}
                onChange={(e) => setGenTopic(e.target.value)}
                className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs font-medium"
              >
                {generatorTopics.map((t) => (
                  <option key={t} value={t}>
                    Skill: {t}
                  </option>
                ))}
              </select>
              <select
                aria-label="Challenge Difficulty"
                value={genDifficulty}
                onChange={(e) => setGenDifficulty(e.target.value)}
                className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs font-medium"
              >
                <option value="Beginner">Beginner</option>
                <option value="Intermediate">Intermediate</option>
                <option value="Advanced">Advanced</option>
              </select>
              <button
                type="button"
                disabled={generating}
                onClick={generateNewProblem}
                className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] disabled:opacity-50 text-white text-xs font-semibold shadow-sm"
              >
                <Sparkles className="w-3.5 h-3.5" />
                {generating ? "Generating..." : "Generate AI Challenge"}
              </button>
              <button
                type="button"
                onClick={pickRandomProblem}
                className="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl border border-[var(--border-color)] hover:bg-[var(--bg-elevated)] text-xs font-medium"
              >
                <Shuffle className="w-3.5 h-3.5" /> Random
              </button>
            </div>
          </div>

          {/* Search, Filter & Problem Selector Bar */}
          <div className="surface-card rounded-2xl p-4 space-y-3">
            <div className="flex flex-col md:flex-row gap-3">
              <div className="relative flex-1">
                <Search className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-1/2 -translate-y-1/2" />
                <input
                  type="text"
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  placeholder="Search problems by title or skill..."
                  className="w-full pl-9 pr-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs"
                />
              </div>
              <select
                value={selectedSkill}
                onChange={(e) => setSelectedSkill(e.target.value)}
                className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs"
              >
                <option value="All">All Skills ({problems.length})</option>
                {availableProblemSkills.map((s) => (
                  <option key={s} value={s}>
                    {s}
                  </option>
                ))}
              </select>
              <select
                value={selectedDiffFilter}
                onChange={(e) => setSelectedDiffFilter(e.target.value)}
                className="px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs"
              >
                <option value="All">All Difficulties</option>
                <option value="Beginner">Beginner</option>
                <option value="Intermediate">Intermediate</option>
                <option value="Advanced">Advanced</option>
              </select>
            </div>

            <div className="flex gap-2 overflow-x-auto pb-1">
              {filteredProblems.length === 0 ? (
                <div className="text-xs text-[var(--text-secondary)] py-2">
                  No problems match your filter. Click <strong>Generate AI Challenge</strong> above to create one!
                </div>
              ) : (
                filteredProblems.map((p) => (
                  <button
                    key={p.id}
                    onClick={() => selectProblem(p, language)}
                    className={`shrink-0 px-3.5 py-2 rounded-xl text-left border transition-all ${
                      active?.id === p.id
                        ? "border-[#7C3AED] bg-[#7C3AED]/15 text-[var(--text-primary)]"
                        : "bg-[var(--bg-primary)] border-[var(--border-color)] hover:border-[#06B6D4]/50"
                    }`}
                  >
                    <div className="text-xs font-semibold whitespace-nowrap">{p.title}</div>
                    <div className="flex items-center gap-1.5 mt-0.5 text-[10px] text-[var(--text-secondary)]">
                      <span className="text-[#06B6D4]">{p.skillName}</span>
                      <span>•</span>
                      <span>{p.difficulty}</span>
                    </div>
                  </button>
                ))
              )}
            </div>
          </div>

          {/* 2-Pane Coding Workspace */}
          {active && (
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
              {/* Left Pane: Problem Details & Submission History */}
              <div className="surface-card rounded-2xl p-5 flex flex-col space-y-4">
                <div className="flex items-center justify-between border-b border-[var(--border-color)] pb-3">
                  <div className="flex items-center gap-2">
                    <button
                      type="button"
                      onClick={() => handleTabChange("problem")}
                      className={`inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold ${
                        leftTab === "problem"
                          ? "bg-[#7C3AED] text-white"
                          : "text-[var(--text-secondary)] hover:bg-[var(--bg-elevated)]"
                      }`}
                    >
                      <Layers className="w-3.5 h-3.5" /> Problem
                    </button>
                    <button
                      type="button"
                      onClick={() => handleTabChange("submissions")}
                      className={`inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold ${
                        leftTab === "submissions"
                          ? "bg-[#7C3AED] text-white"
                          : "text-[var(--text-secondary)] hover:bg-[var(--bg-elevated)]"
                      }`}
                    >
                      <History className="w-3.5 h-3.5" /> Submissions
                    </button>
                  </div>
                  <div className="flex items-center gap-2 text-[11px] text-[var(--text-secondary)]">
                    <span className="px-2 py-0.5 rounded-full bg-[#7C3AED]/15 text-[#7C3AED] font-medium">
                      {active.skillName}
                    </span>
                    <span className="px-2 py-0.5 rounded-full bg-[#06B6D4]/15 text-[#06B6D4] font-medium">
                      {active.difficulty}
                    </span>
                  </div>
                </div>

                {leftTab === "problem" ? (
                  <div className="space-y-4">
                    <div>
                      <h2 className="text-xl font-bold">{active.title}</h2>
                      <div className="flex items-center gap-3 text-[11px] text-[var(--text-secondary)] mt-1">
                        <span className="inline-flex items-center gap-1">
                          <Clock className="w-3 h-3" /> Time Limit: {active.timeLimitMs}ms
                        </span>
                        <span>Memory: {active.memoryLimitMb ?? 128}MB</span>
                      </div>
                    </div>

                    <p className="text-sm text-[var(--text-secondary)] leading-relaxed whitespace-pre-wrap">
                      {active.description}
                    </p>

                    {parsedExamples.length > 0 && (
                      <div className="space-y-2">
                        <h3 className="text-xs font-semibold uppercase text-[var(--text-secondary)]">Examples</h3>
                        {parsedExamples.map((ex, idx) => (
                          <div
                            key={idx}
                            className="text-xs p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] space-y-1 font-mono"
                          >
                            <div>
                              <span className="text-[var(--text-secondary)]">Input:</span> {ex.input}
                            </div>
                            <div>
                              <span className="text-[var(--text-secondary)]">Output:</span>{" "}
                              <span className="text-[#06B6D4] font-semibold">{ex.output}</span>
                            </div>
                            {ex.explanation && (
                              <div className="text-[var(--text-secondary)] font-sans pt-0.5">{ex.explanation}</div>
                            )}
                          </div>
                        ))}
                      </div>
                    )}

                    <div>
                      <h3 className="text-xs font-semibold uppercase text-[var(--text-secondary)] mb-1">Constraints</h3>
                      <pre className="text-xs p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] whitespace-pre-wrap font-mono">
                        {active.constraints}
                      </pre>
                    </div>
                  </div>
                ) : (
                  <div className="space-y-2">
                    {loadingSubs ? (
                      <LoadingSkeleton rows={3} />
                    ) : submissions.length === 0 ? (
                      <div className="text-xs text-[var(--text-secondary)] py-8 text-center">
                        No submissions yet for this problem. Write your solution and click <strong>Submit</strong>!
                      </div>
                    ) : (
                      submissions.map((sub) => (
                        <div
                          key={sub.id}
                          className="p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] flex items-center justify-between text-xs"
                        >
                          <div>
                            <div
                              className={`font-semibold ${
                                sub.status === "Accepted" ? "text-[#10B981]" : "text-[#F59E0B]"
                              }`}
                            >
                              {sub.status} ({sub.passedTestCases}/{sub.totalTestCases})
                            </div>
                            <div className="text-[11px] text-[var(--text-secondary)] mt-0.5">
                              {sub.language} • {sub.executionTimeMs} ms
                            </div>
                          </div>
                          <div className="text-[11px] text-[var(--text-secondary)]">
                            {new Date(sub.createdAt).toLocaleString()}
                          </div>
                        </div>
                      ))
                    )}
                  </div>
                )}
              </div>

              {/* Right Pane: Code Editor & Test Case Output */}
              <div className="space-y-4">
                <div className="surface-card rounded-2xl p-4 space-y-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div className="flex items-center gap-2">
                      <select
                        aria-label="Programming Language"
                        value={language}
                        onChange={(e) => handleLangChange(e.target.value as "javascript" | "python" | "csharp")}
                        className="px-3 py-1.5 rounded-lg bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs font-medium"
                      >
                        <option value="javascript">JavaScript (Node)</option>
                        <option value="python">Python 3</option>
                        <option value="csharp">C# (.NET 10)</option>
                      </select>
                      <button
                        type="button"
                        onClick={() => active && setCode(getStarter(active, language))}
                        title="Reset to starter code"
                        className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg border border-[var(--border-color)] text-xs hover:bg-[var(--bg-elevated)]"
                      >
                        <RotateCcw className="w-3.5 h-3.5" /> Reset
                      </button>
                    </div>

                    <div className="flex gap-2">
                      <button
                        type="button"
                        disabled={running}
                        onClick={() => execute(false)}
                        className="inline-flex items-center gap-1.5 px-3.5 py-1.5 rounded-xl border border-[var(--border-color)] text-xs font-semibold hover:bg-[var(--bg-elevated)] disabled:opacity-50"
                      >
                        <Play className="w-3.5 h-3.5" /> Run Sample
                      </button>
                      <button
                        type="button"
                        disabled={running}
                        onClick={() => execute(true)}
                        className="inline-flex items-center gap-1.5 px-4 py-1.5 rounded-xl bg-[#10B981] hover:bg-emerald-600 text-white text-xs font-semibold disabled:opacity-50"
                      >
                        <Send className="w-3.5 h-3.5" /> {running ? "Executing..." : "Submit"}
                      </button>
                    </div>
                  </div>

                  <textarea
                    rows={15}
                    value={code}
                    onChange={(e) => setCode(e.target.value)}
                    spellCheck={false}
                    className="w-full p-3.5 rounded-xl bg-[#0B1020] text-[#F9FAFB] font-mono text-xs leading-relaxed border border-[var(--border-color)] focus:outline-none focus:border-[#7C3AED]"
                  />
                </div>

                {result && (
                  <div className="surface-card rounded-2xl p-4 space-y-3">
                    <div className="flex items-center justify-between">
                      <span
                        className={`font-semibold text-sm ${
                          result.status === "Accepted" ? "text-[#10B981]" : "text-[#F59E0B]"
                        }`}
                      >
                        {result.status} ({result.passedTestCases}/{result.totalTestCases} test cases passed)
                      </span>
                      <span className="text-xs text-[var(--text-secondary)]">{result.executionTimeMs} ms</span>
                    </div>
                    {result.errorMessage && (
                      <pre className="text-xs text-red-400 bg-red-500/10 p-2.5 rounded-lg whitespace-pre-wrap">
                        {result.errorMessage}
                      </pre>
                    )}
                    <div className="space-y-2">
                      {result.testCases.map((tc) => (
                        <div
                          key={tc.index}
                          className={`p-3 rounded-xl border text-xs flex items-start justify-between gap-3 ${
                            tc.passed
                              ? "border-[#10B981]/30 bg-[#10B981]/5"
                              : "border-red-500/30 bg-red-500/5"
                          }`}
                        >
                          <div className="space-y-1 font-mono min-w-0">
                            <div className="font-sans font-semibold">Case #{tc.index}</div>
                            <div className="text-[var(--text-secondary)] break-all">
                              Input: <code>{tc.input.replace(/\n/g, " | ")}</code>
                            </div>
                            <div>
                              Expected: <code className="text-[#06B6D4]">{tc.expectedOutput}</code> • Output:{" "}
                              <code className={tc.passed ? "text-[#10B981]" : "text-red-400"}>
                                {tc.actualOutput || tc.error || "(empty)"}
                              </code>
                            </div>
                          </div>
                          {tc.passed ? (
                            <CheckCircle2 className="w-4 h-4 text-[#10B981] shrink-0 mt-0.5" />
                          ) : (
                            <XCircle className="w-4 h-4 text-red-400 shrink-0 mt-0.5" />
                          )}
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
