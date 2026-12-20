"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import { Brain, CheckCircle2, Clock, Flag, Sparkles, XCircle } from "lucide-react";

interface Skill {
  id: string;
  name: string;
  isPopular: boolean;
}
interface Category {
  id: string;
  name: string;
  skills: Skill[];
}
interface AssessmentSummary {
  id: string;
  skillId: string;
  skillName: string;
  title: string;
  description: string;
  difficulty: string;
  durationMinutes: number;
  questionCount: number;
  isAIGenerated: boolean;
}
interface Question {
  questionId: string;
  questionText: string;
  questionType: string;
  topic: string;
  orderIndex: number;
  options: { id: string; optionText: string }[];
}
interface AttemptDetail {
  attemptId: string;
  title: string;
  skillName: string;
  difficulty: string;
  durationMinutes: number;
  questions: Question[];
}
interface ResultData {
  attemptId: string;
  assessmentTitle: string;
  skillName: string;
  totalQuestions: number;
  correctAnswers: number;
  incorrectAnswers: number;
  unansweredQuestions: number;
  percentageScore: number;
  timeTakenSeconds: number;
  passed: boolean;
  topicPerformance: { topic: string; correct: number; total: number; percentage: number }[];
  aiAnalysis?: {
    strongTopics: string[];
    weakTopics: string[];
    knowledgeGaps: string[];
    recommendedTopics: string[];
    suggestedResources: string[];
  };
  questionReviews: {
    questionId: string;
    questionText: string;
    topic: string;
    selectedAnswer?: string;
    correctAnswer: string;
    isCorrect: boolean;
    explanation: string;
    aiEvaluationFeedback?: string;
  }[];
  certificateId?: string;
}

export default function AssessmentsPage() {
  const { showToast } = useToast();
  const [categories, setCategories] = useState<Category[]>([]);
  const [assessments, setAssessments] = useState<AssessmentSummary[]>([]);
  const [loading, setLoading] = useState(true);

  const [selectedSkillId, setSelectedSkillId] = useState("");
  const [activeCategory, setActiveCategory] = useState("All");
  const [searchSkill, setSearchSkill] = useState("");
  const [history, setHistory] = useState<{ attemptId: string; title: string; skillName: string; percentageScore: number; passed: boolean; completedAt: string }[]>([]);
  const [difficulty, setDifficulty] = useState(2); // Intermediate
  const [starting, setStarting] = useState(false);

  const [attempt, setAttempt] = useState<AttemptDetail | null>(null);
  const [currentIdx, setCurrentIdx] = useState(0);
  const [answers, setAnswers] = useState<Record<string, { selectedOptionId?: string; shortAnswerText?: string; marked?: boolean }>>({});
  const [secondsLeft, setSecondsLeft] = useState(0);
  const [elapsed, setElapsed] = useState(0);
  const [submitting, setSubmitting] = useState(false);
  const [result, setResult] = useState<ResultData | null>(null);

  useEffect(() => {
    Promise.all([
      apiFetch<Category[]>("/api/skills"),
      apiFetch<AssessmentSummary[]>("/api/assessments"),
      apiFetch<{ attemptId: string; title: string; skillName: string; percentageScore: number; passed: boolean; completedAt: string }[]>("/api/assessments/history").catch(() => []),
    ])
      .then(([cats, asmts, hist]) => {
        setCategories(cats);
        setAssessments(asmts);
        setHistory(hist);
        if (cats[0]?.skills[0]) setSelectedSkillId(cats[0].skills[0].id);
      })
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  }, [showToast]);

  useEffect(() => {
    if (!attempt || result) return;
    const timer = setInterval(() => {
      setElapsed((e) => e + 1);
      setSecondsLeft((s) => (s > 0 ? s - 1 : 0));
    }, 1000);
    return () => clearInterval(timer);
  }, [attempt, result]);

  const startAssessment = async (payload: { assessmentId?: string; skillId?: string; useAI: boolean }) => {
    setStarting(true);
    setResult(null);
    try {
      const res = await apiFetch<AttemptDetail>("/api/assessments/start", {
        method: "POST",
        body: JSON.stringify({
          assessmentId: payload.assessmentId,
          skillId: payload.skillId,
          difficulty,
          questionCount: 5,
          useAI: payload.useAI,
        }),
      });
      setAttempt(res);
      setCurrentIdx(0);
      setAnswers({});
      setElapsed(0);
      setSecondsLeft(res.durationMinutes * 60);
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not start assessment", "error");
    } finally {
      setStarting(false);
    }
  };

  const updateAnswer = async (qId: string, patch: { selectedOptionId?: string; shortAnswerText?: string; marked?: boolean }) => {
    if (!attempt) return;
    const next = { ...answers[qId], ...patch };
    setAnswers((prev) => ({ ...prev, [qId]: next }));
    try {
      await apiFetch("/api/assessments/save-answer", {
        method: "POST",
        body: JSON.stringify({
          attemptId: attempt.attemptId,
          questionId: qId,
          selectedOptionId: next.selectedOptionId || null,
          shortAnswerText: next.shortAnswerText || null,
          isMarkedForReview: Boolean(next.marked),
        }),
      });
    } catch {
      // silent auto-save retry on submit
    }
  };

  const submitAssessment = async () => {
    if (!attempt) return;
    setSubmitting(true);
    try {
      const finalAnswers = Object.entries(answers).map(([questionId, a]) => ({
        attemptId: attempt.attemptId,
        questionId,
        selectedOptionId: a.selectedOptionId || null,
        shortAnswerText: a.shortAnswerText || null,
        isMarkedForReview: Boolean(a.marked),
      }));
      const res = await apiFetch<ResultData>("/api/assessments/submit", {
        method: "POST",
        body: JSON.stringify({
          attemptId: attempt.attemptId,
          timeTakenSeconds: elapsed,
          finalAnswers,
        }),
      });
      setResult(res);
      showToast(res.passed ? "Assessment passed! Certificate earned." : "Assessment completed.", res.passed ? "success" : "info");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to submit", "error");
    } finally {
      setSubmitting(false);
    }
  };

  const formatTime = (s: number) => `${Math.floor(s / 60).toString().padStart(2, "0")}:${(s % 60).toString().padStart(2, "0")}`;

  return (
    <DashboardShell>
      {loading ? (
        <LoadingSkeleton rows={4} />
      ) : result ? (
        <div className="space-y-6">
          <div className="surface-card rounded-2xl p-6 flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div>
              <span className={`text-xs font-semibold px-2.5 py-1 rounded-full ${result.passed ? "bg-[#10B981]/15 text-[#10B981]" : "bg-[#F59E0B]/15 text-[#F59E0B]"}`}>
                {result.passed ? "PASSED" : "NEEDS PRACTICE"}
              </span>
              <h1 className="text-2xl font-bold mt-2">{result.assessmentTitle}</h1>
              <p className="text-sm text-[var(--text-secondary)]">
                Score: <strong className="text-[#06B6D4]">{result.percentageScore}%</strong> ({result.correctAnswers}/{result.totalQuestions} correct) • Time: {formatTime(result.timeTakenSeconds)}
              </p>
            </div>
            <button
              onClick={() => {
                setAttempt(null);
                setResult(null);
              }}
              className="px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-sm font-semibold"
            >
              Back to Assessments
            </button>
          </div>

          {result.aiAnalysis && (
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              <div className="surface-card rounded-2xl p-5 space-y-2">
                <h2 className="font-semibold text-sm text-[#10B981]">Strong Topics</h2>
                <ul className="text-sm space-y-1 text-[var(--text-secondary)]">
                  {result.aiAnalysis.strongTopics.map((t, i) => <li key={i}>• {t}</li>)}
                </ul>
              </div>
              <div className="surface-card rounded-2xl p-5 space-y-2">
                <h2 className="font-semibold text-sm text-[#F59E0B]">Weak Topics & Knowledge Gaps</h2>
                <ul className="text-sm space-y-1 text-[var(--text-secondary)]">
                  {result.aiAnalysis.weakTopics.map((t, i) => <li key={i}>• {t}</li>)}
                  {result.aiAnalysis.knowledgeGaps.map((g, i) => <li key={`g-${i}`}>• {g}</li>)}
                </ul>
              </div>
            </div>
          )}

          <div className="surface-card rounded-2xl p-6 space-y-4">
            <h2 className="font-semibold text-base">Detailed Question Review</h2>
            {result.questionReviews.map((qr, i) => (
              <div key={qr.questionId} className="p-4 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)] space-y-2">
                <div className="flex items-start justify-between gap-2">
                  <span className="font-medium text-sm">Q{i + 1}. {qr.questionText}</span>
                  {qr.isCorrect ? <CheckCircle2 className="w-5 h-5 text-[#10B981] shrink-0" /> : <XCircle className="w-5 h-5 text-red-400 shrink-0" />}
                </div>
                <div className="text-xs text-[var(--text-secondary)]">
                  Your answer: <span className="text-[var(--text-primary)]">{qr.selectedAnswer || "Unanswered"}</span> • Correct: <span className="text-[#10B981]">{qr.correctAnswer}</span>
                </div>
                <p className="text-xs text-[#06B6D4]">{qr.aiEvaluationFeedback || qr.explanation}</p>
              </div>
            ))}
          </div>
        </div>
      ) : attempt ? (
        <div className="space-y-6">
          <div className="surface-card rounded-2xl p-4 flex flex-wrap items-center justify-between gap-4">
            <div>
              <h1 className="font-bold text-lg">{attempt.title}</h1>
              <p className="text-xs text-[var(--text-secondary)]">{attempt.skillName} • {attempt.difficulty}</p>
            </div>
            <div className="flex items-center gap-4">
              <div className="flex items-center gap-1.5 text-sm font-mono text-[#06B6D4]">
                <Clock className="w-4 h-4" />
                {formatTime(secondsLeft)}
              </div>
              <button
                onClick={submitAssessment}
                disabled={submitting}
                className="px-4 py-2 rounded-xl bg-[#10B981] hover:bg-emerald-600 text-white text-sm font-semibold"
              >
                {submitting ? "Scoring..." : "Submit Test"}
              </button>
            </div>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-4 gap-6">
            <div className="lg:col-span-3 surface-card rounded-2xl p-6 space-y-5">
              {(() => {
                const q = attempt.questions[currentIdx];
                const ans = answers[q.questionId] || {};
                return (
                  <>
                    <div className="flex items-center justify-between">
                      <span className="text-xs font-medium text-[#06B6D4]">
                        Question {currentIdx + 1} of {attempt.questions.length} • {q.topic}
                      </span>
                      <button
                        onClick={() => updateAnswer(q.questionId, { marked: !ans.marked })}
                        className={`inline-flex items-center gap-1 text-xs px-2.5 py-1 rounded-lg border ${
                          ans.marked ? "border-[#F59E0B] text-[#F59E0B]" : "border-[var(--border-color)] text-[var(--text-secondary)]"
                        }`}
                      >
                        <Flag className="w-3.5 h-3.5" />
                        {ans.marked ? "Marked" : "Mark for Review"}
                      </button>
                    </div>

                    <h2 className="text-lg font-semibold">{q.questionText}</h2>

                    {q.questionType === "ShortAnswer" ? (
                      <textarea
                        rows={4}
                        value={ans.shortAnswerText || ""}
                        onChange={(e) => updateAnswer(q.questionId, { shortAnswerText: e.target.value })}
                        placeholder="Type your concise technical explanation..."
                        className="w-full p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
                      />
                    ) : (
                      <div className="space-y-2.5">
                        {q.options.map((opt) => (
                          <button
                            key={opt.id}
                            onClick={() => updateAnswer(q.questionId, { selectedOptionId: opt.id })}
                            className={`w-full text-left p-3.5 rounded-xl border text-sm transition-colors ${
                              ans.selectedOptionId === opt.id
                                ? "border-[#7C3AED] bg-[#7C3AED]/15 font-medium"
                                : "border-[var(--border-color)] hover:bg-[var(--bg-elevated)]"
                            }`}
                          >
                            {opt.optionText}
                          </button>
                        ))}
                      </div>
                    )}

                    <div className="flex justify-between pt-4">
                      <button
                        disabled={currentIdx === 0}
                        onClick={() => setCurrentIdx((i) => i - 1)}
                        className="px-4 py-2 rounded-xl border border-[var(--border-color)] text-sm disabled:opacity-40"
                      >
                        Previous
                      </button>
                      <button
                        disabled={currentIdx === attempt.questions.length - 1}
                        onClick={() => setCurrentIdx((i) => i + 1)}
                        className="px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-sm font-medium disabled:opacity-40"
                      >
                        Next Question
                      </button>
                    </div>
                  </>
                );
              })()}
            </div>

            <div className="surface-card rounded-2xl p-5 space-y-3 h-fit">
              <h3 className="text-xs font-semibold uppercase tracking-wider text-[var(--text-secondary)]">Question Navigator</h3>
              <div className="grid grid-cols-5 gap-2">
                {attempt.questions.map((q, idx) => {
                  const a = answers[q.questionId];
                  const answered = Boolean(a?.selectedOptionId || a?.shortAnswerText);
                  return (
                    <button
                      key={q.questionId}
                      onClick={() => setCurrentIdx(idx)}
                      className={`h-9 rounded-lg text-xs font-semibold border ${
                        idx === currentIdx
                          ? "border-[#06B6D4] bg-[#06B6D4]/20"
                          : a?.marked
                          ? "border-[#F59E0B] bg-[#F59E0B]/15 text-[#F59E0B]"
                          : answered
                          ? "border-[#10B981]/50 bg-[#10B981]/15 text-[#10B981]"
                          : "border-[var(--border-color)]"
                      }`}
                    >
                      {idx + 1}
                    </button>
                  );
                })}
              </div>
            </div>
          </div>
        </div>
      ) : (
        <div className="space-y-8">
          <div className="surface-card rounded-2xl p-6 space-y-4 border-[#7C3AED]/30">
            <div className="flex items-center gap-2 font-semibold text-lg">
              <Sparkles className="w-5 h-5 text-[#7C3AED]" />
              <span>Generate Custom AI Skill Assessment</span>
            </div>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
              <select
                value={selectedSkillId}
                onChange={(e) => setSelectedSkillId(e.target.value)}
                className="px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
              >
                {categories.map((cat) => (
                  <optgroup key={cat.id} label={cat.name}>
                    {cat.skills.map((sk) => (
                      <option key={sk.id} value={sk.id}>{sk.name}</option>
                    ))}
                  </optgroup>
                ))}
              </select>

              <select
                value={difficulty}
                onChange={(e) => setDifficulty(Number(e.target.value))}
                className="px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
              >
                <option value={1}>Beginner</option>
                <option value={2}>Intermediate</option>
                <option value={3}>Advanced</option>
              </select>

              <button
                disabled={starting || !selectedSkillId}
                onClick={() => startAssessment({ skillId: selectedSkillId, useAI: true })}
                className="px-4 py-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] text-white text-sm font-semibold"
              >
                {starting ? "Generating with AI..." : "Generate & Start Test"}
              </button>
            </div>
          </div>

          <div className="space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <h2 className="text-xl font-bold">All Skill Assessments ({assessments.length})</h2>
              <input
                value={searchSkill}
                onChange={(e) => setSearchSkill(e.target.value)}
                placeholder="Filter by skill or title..."
                className="px-3 py-2 rounded-xl bg-[var(--bg-secondary)] border border-[var(--border-color)] text-sm w-full sm:w-64"
              />
            </div>

            <div className="flex flex-wrap gap-2">
              <button
                onClick={() => setActiveCategory("All")}
                className={`px-3 py-1.5 rounded-xl text-xs font-semibold border ${activeCategory === "All" ? "border-[#7C3AED] bg-[#7C3AED]/15 text-[#7C3AED]" : "surface-card"}`}
              >
                All Categories
              </button>
              {categories.map((cat) => (
                <button
                  key={cat.id}
                  onClick={() => setActiveCategory(cat.name)}
                  className={`px-3 py-1.5 rounded-xl text-xs font-semibold border ${activeCategory === cat.name ? "border-[#7C3AED] bg-[#7C3AED]/15 text-[#7C3AED]" : "surface-card"}`}
                >
                  {cat.name} ({cat.skills.length})
                </button>
              ))}
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
              {assessments
                .filter((a) => {
                  const catMatch =
                    activeCategory === "All" ||
                    categories.find((c) => c.name === activeCategory)?.skills.some((s) => s.id === a.skillId);
                  const textMatch =
                    !searchSkill.trim() ||
                    a.title.toLowerCase().includes(searchSkill.toLowerCase()) ||
                    a.skillName.toLowerCase().includes(searchSkill.toLowerCase());
                  return catMatch && textMatch;
                })
                .map((a) => (
                <div key={a.id} className="surface-card rounded-2xl p-5 flex flex-col justify-between gap-4">
                  <div>
                    <div className="flex items-center justify-between text-xs text-[#06B6D4] font-medium">
                      <span>{a.skillName}</span>
                      <span>{a.difficulty} • {a.durationMinutes}m</span>
                    </div>
                    <h3 className="font-semibold text-base mt-1">{a.title}</h3>
                    <p className="text-xs text-[var(--text-secondary)] mt-1">{a.description}</p>
                  </div>
                  <button
                    disabled={starting}
                    onClick={() => startAssessment({ assessmentId: a.id, useAI: false })}
                    className="inline-flex items-center justify-center gap-2 px-4 py-2 rounded-xl bg-[var(--bg-elevated)] hover:bg-[#7C3AED] hover:text-white text-sm font-medium transition-colors"
                  >
                    <Brain className="w-4 h-4" />
                    Start Assessment ({a.questionCount} {a.questionCount === 1 ? "Q" : "Qs"})
                  </button>
                </div>
              ))}
            </div>
          </div>

          {history.length > 0 && (
            <div className="surface-card rounded-2xl p-6 space-y-3">
              <h3 className="font-semibold text-base">Recent Assessment History</h3>
              <div className="space-y-2">
                {history.slice(0, 6).map((h) => (
                  <div key={h.attemptId} className="p-3 rounded-xl bg-[var(--bg-elevated)] flex justify-between items-center text-sm">
                    <div>
                      <span className="font-medium">{h.title}</span>
                      <span className="text-xs text-[var(--text-secondary)] ml-2">({h.skillName})</span>
                    </div>
                    <span className={`font-semibold ${h.passed ? "text-[#10B981]" : "text-[#F59E0B]"}`}>
                      {h.percentageScore}%
                    </span>
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>
      )}
    </DashboardShell>
  );
}
