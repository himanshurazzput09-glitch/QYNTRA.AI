"use client";

import React, { useEffect, useMemo, useState } from "react";
import Link from "next/link";
import { DashboardShell } from "@/components/DashboardShell";
import { LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import {
  ArrowLeft,
  ArrowRight,
  Award,
  Bookmark,
  BookOpen,
  CheckCircle2,
  ClipboardCheck,
  Clock,
  Lightbulb,
  Lock,
  RefreshCw,
  Search,
  Sparkles,
  Target,
  XCircle,
} from "lucide-react";

interface Course {
  id: string;
  categoryName: string;
  title: string;
  summary: string;
  difficulty: string;
  estimatedHours: number;
  moduleCount: number;
  lessonCount: number;
  isEnrolled: boolean;
  isBookmarked: boolean;
  progressPercentage: number;
  isCompleted: boolean;
}

interface LessonItem {
  id: string;
  title: string;
  content: string;
  durationMinutes: number;
  orderIndex: number;
  isCompleted: boolean;
}

interface CourseDetail {
  id: string;
  categoryName: string;
  title: string;
  summary: string;
  description: string;
  difficulty: string;
  estimatedHours: number;
  passingScore: number;
  isEnrolled: boolean;
  progressPercentage: number;
  isCompleted: boolean;
  modules: {
    id: string;
    title: string;
    description: string;
    orderIndex: number;
    lessons: LessonItem[];
  }[];
}

interface StudyGuide {
  lessonId: string;
  lessonTitle: string;
  overview: string;
  sections: { heading: string; body: string }[];
  realWorldExample: string;
  keyTakeaways: string[];
  practiceTask: string;
}

interface FinalTest {
  testId: string;
  courseId: string;
  courseTitle: string;
  passingScore: number;
  questions: {
    index: number;
    questionText: string;
    topic: string;
    options: string[];
  }[];
}

interface TestResult {
  scorePercentage: number;
  correctCount: number;
  totalCount: number;
  passingScore: number;
  passed: boolean;
  certificateIssued: boolean;
  message: string;
  feedback: {
    index: number;
    questionText: string;
    selectedOption: number;
    correctOption: number;
    isCorrect: boolean;
    explanation: string;
  }[];
}

const MIN_READ_SECONDS = 8;

export default function CoursesPage() {
  const { showToast } = useToast();
  const [courses, setCourses] = useState<Course[]>([]);
  const [search, setSearch] = useState("");
  const [detail, setDetail] = useState<CourseDetail | null>(null);
  const [loading, setLoading] = useState(true);

  // Classroom state
  const [activeView, setActiveView] = useState<"lesson" | "test">("lesson");
  const [activeLessonId, setActiveLessonId] = useState<string | null>(null);
  const [studyGuide, setStudyGuide] = useState<StudyGuide | null>(null);
  const [loadingStudy, setLoadingStudy] = useState(false);
  const [completing, setCompleting] = useState(false);
  const [readCountdown, setReadCountdown] = useState(0);

  // Final Test state
  const [finalTest, setFinalTest] = useState<FinalTest | null>(null);
  const [loadingTest, setLoadingTest] = useState(false);
  const [answers, setAnswers] = useState<Record<number, number>>({});
  const [submittingTest, setSubmittingTest] = useState(false);
  const [testResult, setTestResult] = useState<TestResult | null>(null);

  const load = (q = search) => {
    apiFetch<Course[]>(`/api/courses${q ? `?search=${encodeURIComponent(q)}` : ""}`)
      .then((list) =>
        setCourses(
          list.map((c) => ({
            ...c,
            progressPercentage: Math.min(100, Math.max(0, c.progressPercentage)),
          }))
        )
      )
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  };

  useEffect(() => {
    load("");
  }, []);

  // Flattened ordered lessons for sequential topic-by-topic unlocking
  const orderedLessons = useMemo(() => {
    if (!detail) return [];
    return [...detail.modules]
      .sort((a, b) => a.orderIndex - b.orderIndex)
      .flatMap((m) =>
        [...m.lessons]
          .sort((a, b) => a.orderIndex - b.orderIndex)
          .map((l) => ({ ...l, moduleTitle: m.title }))
      );
  }, [detail]);

  const allLessonsCompleted =
    orderedLessons.length > 0 && orderedLessons.every((l) => l.isCompleted);

  const isLessonUnlocked = (index: number) => {
    if (index === 0) return true;
    return orderedLessons.slice(0, index).every((l) => l.isCompleted);
  };

  // Reading countdown timer for active uncompleted lesson
  useEffect(() => {
    if (!detail || activeView !== "lesson" || !activeLessonId) return;
    const lesson = orderedLessons.find((l) => l.id === activeLessonId);
    if (!lesson || lesson.isCompleted) {
      setReadCountdown(0);
      return;
    }
    if (readCountdown <= 0) return;
    const t = setTimeout(() => setReadCountdown((c) => c - 1), 1000);
    return () => clearTimeout(t);
  }, [readCountdown, activeView, activeLessonId, detail, orderedLessons]);

  const fetchStudyGuide = async (courseId: string, lesson: LessonItem) => {
    setLoadingStudy(true);
    setStudyGuide(null);
    if (!lesson.isCompleted) {
      setReadCountdown(MIN_READ_SECONDS);
    } else {
      setReadCountdown(0);
    }
    try {
      const guide = await apiFetch<StudyGuide>(
        `/api/courses/${courseId}/lessons/${lesson.id}/study`
      );
      setStudyGuide(guide);
    } catch {
      setStudyGuide({
        lessonId: lesson.id,
        lessonTitle: lesson.title,
        overview: lesson.content,
        sections: [
          {
            heading: "Key Concept",
            body: lesson.content,
          },
        ],
        realWorldExample:
          "Apply this concept step by step in your next project or coding assignment.",
        keyTakeaways: [
          `Understand the core idea of ${lesson.title}.`,
          "Practice with small real-world examples before taking the Final Test.",
        ],
        practiceTask: `Summarize ${lesson.title} in 3 lines using your own words.`,
      });
    } finally {
      setLoadingStudy(false);
    }
  };

  const openCourse = async (id: string, preserveLessonId?: string) => {
    try {
      const d = await apiFetch<CourseDetail>(`/api/courses/${id}`);
      const safeDetail: CourseDetail = {
        ...d,
        progressPercentage: Math.min(100, Math.max(0, d.progressPercentage)),
      };
      setDetail(safeDetail);
      setTestResult(null);
      setFinalTest(null);
      setAnswers({});

      const flat = [...safeDetail.modules]
        .sort((a, b) => a.orderIndex - b.orderIndex)
        .flatMap((m) => [...m.lessons].sort((a, b) => a.orderIndex - b.orderIndex));

      if (flat.length === 0) return;

      const target =
        (preserveLessonId && flat.find((l) => l.id === preserveLessonId)) ||
        flat.find((l) => !l.isCompleted) ||
        flat[0];

      setActiveView("lesson");
      setActiveLessonId(target.id);
      void fetchStudyGuide(safeDetail.id, target);
    } catch (e) {
      showToast(e instanceof Error ? e.message : "Failed to load course", "error");
    }
  };

  const enroll = async (id: string) => {
    try {
      await apiFetch(`/api/courses/${id}/enroll`, { method: "POST" });
      showToast("Enrolled! Start reading Topic 1 to unlock the course step by step.", "success");
      load();
      await openCourse(id);
    } catch (e) {
      showToast(e instanceof Error ? e.message : "Enrollment failed", "error");
    }
  };

  const toggleBookmark = async (id: string) => {
    await apiFetch(`/api/courses/${id}/bookmark`, { method: "POST" });
    load();
  };

  const selectLesson = (lesson: LessonItem, index: number) => {
    if (!detail) return;
    if (!isLessonUnlocked(index)) {
      showToast("Pehle pichhla topic padh kar complete karo!", "warning");
      return;
    }
    setActiveView("lesson");
    setActiveLessonId(lesson.id);
    void fetchStudyGuide(detail.id, lesson);
  };

  const completeLesson = async (lessonId: string) => {
    if (!detail) return;
    setCompleting(true);
    try {
      const res = await apiFetch<{
        progressPercentage: number;
        isCompleted: boolean;
        allLessonsCompleted: boolean;
        finalTestUnlocked: boolean;
      }>(`/api/courses/${detail.id}/lessons/${lessonId}/complete`, { method: "POST" });

      const updated = await apiFetch<CourseDetail>(`/api/courses/${detail.id}`);
      const safeDetail: CourseDetail = {
        ...updated,
        progressPercentage: Math.min(100, Math.max(0, updated.progressPercentage)),
      };
      setDetail(safeDetail);
      load();

      const flat = [...safeDetail.modules]
        .sort((a, b) => a.orderIndex - b.orderIndex)
        .flatMap((m) => [...m.lessons].sort((a, b) => a.orderIndex - b.orderIndex));
      const idx = flat.findIndex((l) => l.id === lessonId);

      if (res.finalTestUnlocked || res.allLessonsCompleted) {
        showToast(
          "Saare topics complete! Ab Final Course Test pass karo certificate ke liye.",
          "success"
        );
        void startFinalTest(safeDetail.id);
      } else if (idx >= 0 && idx + 1 < flat.length) {
        const next = flat[idx + 1];
        showToast(`Topic complete (${res.progressPercentage}%)! Next topic unlocked.`, "success");
        setActiveView("lesson");
        setActiveLessonId(next.id);
        void fetchStudyGuide(safeDetail.id, next);
      }
    } catch (e) {
      showToast(e instanceof Error ? e.message : "Could not complete topic", "error");
    } finally {
      setCompleting(false);
    }
  };

  const startFinalTest = async (courseIdOverride?: string) => {
    const cid = courseIdOverride ?? detail?.id;
    if (!cid) return;
    setActiveView("test");
    setLoadingTest(true);
    setTestResult(null);
    setAnswers({});
    try {
      const test = await apiFetch<FinalTest>(`/api/courses/${cid}/final-test`);
      setFinalTest(test);
    } catch (e) {
      showToast(
        e instanceof Error ? e.message : "Complete all topics first to unlock the test.",
        "warning"
      );
      setActiveView("lesson");
    } finally {
      setLoadingTest(false);
    }
  };

  const submitFinalTest = async () => {
    if (!detail || !finalTest) return;
    if (Object.keys(answers).length < finalTest.questions.length) {
      showToast("Please answer all questions before submitting.", "warning");
      return;
    }
    setSubmittingTest(true);
    try {
      const result = await apiFetch<TestResult>(`/api/courses/${detail.id}/final-test/submit`, {
        method: "POST",
        body: JSON.stringify({ testId: finalTest.testId, answers }),
      });
      setTestResult(result);
      showToast(result.message, result.passed ? "success" : "warning");
      if (result.passed) {
        const updated = await apiFetch<CourseDetail>(`/api/courses/${detail.id}`);
        setDetail({
          ...updated,
          progressPercentage: Math.min(100, Math.max(0, updated.progressPercentage)),
        });
        load();
      }
    } catch (e) {
      showToast(e instanceof Error ? e.message : "Test submission failed", "error");
    } finally {
      setSubmittingTest(false);
    }
  };

  const activeLessonIndex = orderedLessons.findIndex((l) => l.id === activeLessonId);
  const activeLesson = activeLessonIndex >= 0 ? orderedLessons[activeLessonIndex] : null;

  return (
    <DashboardShell>
      {loading ? (
        <LoadingSkeleton rows={3} />
      ) : detail ? (
        <div className="space-y-5">
          {/* Top Classroom Header */}
          <div className="surface-card rounded-2xl p-5 flex flex-col lg:flex-row lg:items-center justify-between gap-4">
            <div className="space-y-1.5 min-w-0">
              <div className="flex flex-wrap items-center gap-2 text-xs">
                <button
                  type="button"
                  onClick={() => {
                    setDetail(null);
                    setStudyGuide(null);
                    setFinalTest(null);
                    setTestResult(null);
                  }}
                  className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg border border-[var(--border-color)] hover:bg-[var(--bg-elevated)] cursor-pointer"
                >
                  <ArrowLeft className="w-3.5 h-3.5" /> Back
                </button>
                <span className="text-[#06B6D4] font-semibold">
                  {detail.categoryName} • {detail.difficulty}
                </span>
                {detail.isCompleted && (
                  <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full bg-[#10B981]/15 text-[#10B981] font-semibold">
                    <Award className="w-3 h-3" /> Certified
                  </span>
                )}
              </div>
              <h1 className="text-xl sm:text-2xl font-bold truncate">{detail.title}</h1>
            </div>

            <div className="w-full lg:w-64 shrink-0 space-y-1.5">
              <div className="flex justify-between text-xs font-medium">
                <span className="text-[var(--text-secondary)]">Reading Progress</span>
                <span className="text-[#06B6D4]">{Math.min(100, detail.progressPercentage)}%</span>
              </div>
              <div className="h-2 w-full rounded-full bg-[var(--bg-elevated)] overflow-hidden">
                <div
                  className="h-full bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] transition-all"
                  style={{ width: `${Math.min(100, detail.progressPercentage)}%` }}
                />
              </div>
              <p className="text-[11px] text-[var(--text-secondary)]">
                {detail.isCompleted
                  ? "All topics & final test passed!"
                  : allLessonsCompleted
                  ? "Topics done! Pass Final Test to unlock certificate."
                  : "Complete each topic one by one to unlock the Final Test."}
              </p>
            </div>
          </div>

          {/* Split Classroom Layout */}
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
            {/* LEFT: Sequential Syllabus Sidebar */}
            <aside className="lg:col-span-4 surface-card rounded-2xl p-4 space-y-3 h-fit">
              <div className="text-xs font-bold uppercase tracking-wider text-[var(--text-secondary)] px-1">
                Course Syllabus (Step by Step)
              </div>

              <div className="space-y-1.5">
                {orderedLessons.map((lesson, idx) => {
                  const unlocked = isLessonUnlocked(idx);
                  const isActive = activeView === "lesson" && activeLessonId === lesson.id;
                  return (
                    <button
                      key={lesson.id}
                      type="button"
                      onClick={() => selectLesson(lesson, idx)}
                      className={`w-full text-left p-3 rounded-xl border transition-all flex items-start gap-2.5 cursor-pointer ${
                        isActive
                          ? "border-[#7C3AED] bg-[#7C3AED]/15"
                          : lesson.isCompleted
                          ? "border-[#10B981]/30 bg-[#10B981]/5 hover:bg-[#10B981]/10"
                          : unlocked
                          ? "border-[var(--border-color)] bg-[var(--bg-elevated)] hover:border-[#06B6D4]/60"
                          : "border-[var(--border-color)] bg-[var(--bg-primary)] opacity-55"
                      }`}
                    >
                      <div className="mt-0.5 shrink-0">
                        {lesson.isCompleted ? (
                          <CheckCircle2 className="w-4 h-4 text-[#10B981]" />
                        ) : unlocked ? (
                          <BookOpen className="w-4 h-4 text-[#06B6D4]" />
                        ) : (
                          <Lock className="w-4 h-4 text-[var(--text-secondary)]" />
                        )}
                      </div>
                      <div className="min-w-0 flex-1">
                        <div className="text-xs font-semibold truncate">
                          Topic {idx + 1}: {lesson.title}
                        </div>
                        <div className="text-[11px] text-[var(--text-secondary)] mt-0.5 flex items-center gap-1">
                          <Clock className="w-3 h-3" /> {lesson.durationMinutes} min
                          {!unlocked && " • Locked"}
                        </div>
                      </div>
                    </button>
                  );
                })}
              </div>

              {/* Final Course Test Entry */}
              <div className="pt-2 border-t border-[var(--border-color)]">
                <button
                  type="button"
                  onClick={() => {
                    if (!allLessonsCompleted) {
                      showToast(
                        "Finish reading all topics first to unlock the Final Course Test!",
                        "warning"
                      );
                      return;
                    }
                    void startFinalTest();
                  }}
                  className={`w-full text-left p-3.5 rounded-xl border transition-all flex items-center gap-3 cursor-pointer ${
                    activeView === "test"
                      ? "border-[#06B6D4] bg-[#06B6D4]/15"
                      : detail.isCompleted
                      ? "border-[#10B981]/40 bg-[#10B981]/10"
                      : allLessonsCompleted
                      ? "border-[#7C3AED] bg-gradient-to-r from-[#7C3AED]/15 to-[#06B6D4]/15"
                      : "border-[var(--border-color)] bg-[var(--bg-primary)] opacity-60"
                  }`}
                >
                  {detail.isCompleted ? (
                    <Award className="w-5 h-5 text-[#10B981] shrink-0" />
                  ) : allLessonsCompleted ? (
                    <ClipboardCheck className="w-5 h-5 text-[#06B6D4] shrink-0" />
                  ) : (
                    <Lock className="w-5 h-5 text-[var(--text-secondary)] shrink-0" />
                  )}
                  <div className="min-w-0">
                    <div className="text-xs font-bold">Final Course Test (5 MCQs)</div>
                    <div className="text-[11px] text-[var(--text-secondary)]">
                      {detail.isCompleted
                        ? "Passed • Certificate Ready!"
                        : allLessonsCompleted
                        ? `Unlocked • Pass ${Math.min(detail.passingScore || 70, 75)}% for Certificate`
                        : "Locked until all topics completed"}
                    </div>
                  </div>
                </button>
              </div>
            </aside>

            {/* RIGHT: Study Reader OR Final Test OR Certificate */}
            <section className="lg:col-span-8 surface-card rounded-2xl p-6 space-y-5">
              {activeView === "test" ? (
                loadingTest ? (
                  <div className="py-10 text-center space-y-3">
                    <Sparkles className="w-7 h-7 text-[#06B6D4] mx-auto animate-pulse" />
                    <p className="text-sm font-medium">
                      Generating your Final Course Test questions...
                    </p>
                  </div>
                ) : testResult ? (
                  <div className="space-y-5">
                    <div
                      className={`p-5 rounded-2xl border ${
                        testResult.passed
                          ? "border-[#10B981]/40 bg-[#10B981]/10"
                          : "border-amber-500/40 bg-amber-500/10"
                      }`}
                    >
                      <div className="flex flex-wrap items-center justify-between gap-3">
                        <div>
                          <div className="text-xs font-bold uppercase tracking-wider text-[var(--text-secondary)]">
                            Test Result
                          </div>
                          <h2 className="text-2xl font-bold mt-0.5">
                            {testResult.scorePercentage}% ({testResult.correctCount}/
                            {testResult.totalCount} correct)
                          </h2>
                          <p className="text-sm text-[var(--text-secondary)] mt-1">
                            {testResult.message}
                          </p>
                        </div>
                        {testResult.passed ? (
                          <Link
                            href="/dashboard/certificates"
                            className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl bg-[#10B981] text-white text-xs font-semibold"
                          >
                            <Award className="w-4 h-4" /> View Certificate
                          </Link>
                        ) : (
                          <button
                            type="button"
                            onClick={() => startFinalTest()}
                            className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold cursor-pointer"
                          >
                            <RefreshCw className="w-4 h-4" /> Retake Test
                          </button>
                        )}
                      </div>
                    </div>

                    <div className="space-y-3">
                      <h3 className="font-bold text-sm">Question Breakdown &amp; Explanations</h3>
                      {testResult.feedback.map((item) => (
                        <div
                          key={item.index}
                          className={`p-4 rounded-xl border space-y-1.5 text-sm ${
                            item.isCorrect
                              ? "border-[#10B981]/30 bg-[#10B981]/5"
                              : "border-red-500/30 bg-red-500/5"
                          }`}
                        >
                          <div className="flex items-start gap-2 font-medium">
                            {item.isCorrect ? (
                              <CheckCircle2 className="w-4 h-4 text-[#10B981] mt-0.5 shrink-0" />
                            ) : (
                              <XCircle className="w-4 h-4 text-red-400 mt-0.5 shrink-0" />
                            )}
                            <span>
                              Q{item.index + 1}. {item.questionText}
                            </span>
                          </div>
                          <p className="text-xs text-[var(--text-secondary)] pl-6">
                            {item.explanation}
                          </p>
                        </div>
                      ))}
                    </div>
                  </div>
                ) : finalTest ? (
                  <div className="space-y-5">
                    <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[var(--border-color)] pb-4">
                      <div>
                        <h2 className="text-lg font-bold flex items-center gap-2">
                          <ClipboardCheck className="w-5 h-5 text-[#06B6D4]" /> Final Course Test
                        </h2>
                        <p className="text-xs text-[var(--text-secondary)] mt-0.5">
                          Score at least {finalTest.passingScore}% to pass and unlock your verified
                          Course Certificate.
                        </p>
                      </div>
                      <span className="px-3 py-1 rounded-full bg-[var(--bg-elevated)] text-xs font-semibold">
                        {Object.keys(answers).length}/{finalTest.questions.length} Answered
                      </span>
                    </div>

                    <div className="space-y-4">
                      {finalTest.questions.map((q) => (
                        <div
                          key={q.index}
                          className="p-4 rounded-2xl bg-[var(--bg-elevated)] border border-[var(--border-color)] space-y-3"
                        >
                          <div className="text-sm font-semibold">
                            Q{q.index + 1}. {q.questionText}
                          </div>
                          <div className="grid grid-cols-1 gap-2">
                            {q.options.map((opt, optIdx) => {
                              const picked = answers[q.index] === optIdx;
                              return (
                                <button
                                  key={optIdx}
                                  type="button"
                                  onClick={() =>
                                    setAnswers((prev) => ({ ...prev, [q.index]: optIdx }))
                                  }
                                  className={`text-left px-3.5 py-2.5 rounded-xl border text-xs transition-all cursor-pointer ${
                                    picked
                                      ? "border-[#7C3AED] bg-[#7C3AED]/20 text-[var(--text-primary)] font-semibold"
                                      : "border-[var(--border-color)] bg-[var(--bg-primary)] text-[var(--text-secondary)] hover:border-[#06B6D4]/50"
                                  }`}
                                >
                                  {String.fromCharCode(65 + optIdx)}. {opt}
                                </button>
                              );
                            })}
                          </div>
                        </div>
                      ))}
                    </div>

                    <div className="flex justify-end pt-2">
                      <button
                        type="button"
                        disabled={
                          submittingTest ||
                          Object.keys(answers).length < finalTest.questions.length
                        }
                        onClick={submitFinalTest}
                        className="px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-sm font-semibold disabled:opacity-50 cursor-pointer"
                      >
                        {submittingTest ? "Grading Test..." : "Submit Test & Check Certificate"}
                      </button>
                    </div>
                  </div>
                ) : (
                  <p className="text-sm text-[var(--text-secondary)]">
                    Click Final Course Test in the sidebar to begin.
                  </p>
                )
              ) : activeLesson ? (
                loadingStudy ? (
                  <div className="py-10 text-center space-y-3">
                    <Sparkles className="w-7 h-7 text-[#7C3AED] mx-auto animate-pulse" />
                    <p className="text-sm font-medium">
                      Preparing detailed reading notes for Topic {activeLessonIndex + 1}...
                    </p>
                  </div>
                ) : (
                  <>
                    <div className="border-b border-[var(--border-color)] pb-4 flex flex-wrap items-center justify-between gap-2">
                      <div>
                        <span className="text-xs font-semibold text-[#06B6D4]">
                          Topic {activeLessonIndex + 1} of {orderedLessons.length}
                        </span>
                        <h2 className="text-xl font-bold mt-0.5">{activeLesson.title}</h2>
                      </div>
                      <span className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg bg-[var(--bg-elevated)] text-xs text-[var(--text-secondary)]">
                        <Clock className="w-3.5 h-3.5" /> {activeLesson.durationMinutes} min read
                      </span>
                    </div>

                    {studyGuide && (
                      <div className="space-y-4 text-sm leading-relaxed">
                        <div className="p-4 rounded-xl bg-[#7C3AED]/10 border border-[#7C3AED]/25">
                          <div className="text-[11px] font-bold uppercase text-[#7C3AED] mb-1">
                            Overview
                          </div>
                          <p className="text-[var(--text-primary)]">{studyGuide.overview}</p>
                        </div>

                        {studyGuide.sections.map((sec, i) => (
                          <div
                            key={i}
                            className="p-4 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)] space-y-1.5"
                          >
                            <h3 className="font-bold text-sm text-[var(--text-primary)]">
                              {sec.heading}
                            </h3>
                            <p className="text-[var(--text-secondary)] whitespace-pre-wrap">
                              {sec.body}
                            </p>
                          </div>
                        ))}

                        <div className="p-4 rounded-xl bg-[#06B6D4]/10 border border-[#06B6D4]/25 space-y-1">
                          <div className="flex items-center gap-1.5 text-[11px] font-bold uppercase text-[#06B6D4]">
                            <Lightbulb className="w-3.5 h-3.5" /> Real-World Example
                          </div>
                          <p className="text-[var(--text-primary)] whitespace-pre-wrap">
                            {studyGuide.realWorldExample}
                          </p>
                        </div>

                        <div className="p-4 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)] space-y-2">
                          <div className="text-[11px] font-bold uppercase text-[#10B981]">
                            Key Takeaways
                          </div>
                          <ul className="space-y-1 list-disc pl-5 text-[var(--text-secondary)]">
                            {studyGuide.keyTakeaways.map((k, i) => (
                              <li key={i}>{k}</li>
                            ))}
                          </ul>
                        </div>

                        <div className="p-4 rounded-xl bg-amber-500/10 border border-amber-500/25 space-y-1">
                          <div className="flex items-center gap-1.5 text-[11px] font-bold uppercase text-amber-400">
                            <Target className="w-3.5 h-3.5" /> Quick Practice Task
                          </div>
                          <p className="text-[var(--text-primary)]">{studyGuide.practiceTask}</p>
                        </div>
                      </div>
                    )}

                    {/* Action Footer */}
                    <div className="pt-4 border-t border-[var(--border-color)] flex flex-wrap items-center justify-between gap-3">
                      <span className="text-xs text-[var(--text-secondary)]">
                        {activeLesson.isCompleted
                          ? "Topic completed! You can review anytime or move forward."
                          : readCountdown > 0
                          ? `Read carefully — button unlocks in ${readCountdown}s`
                          : "Finished reading? Mark complete to unlock the next step!"}
                      </span>

                      {activeLesson.isCompleted ? (
                        activeLessonIndex + 1 < orderedLessons.length ? (
                          <button
                            type="button"
                            onClick={() =>
                              selectLesson(
                                orderedLessons[activeLessonIndex + 1],
                                activeLessonIndex + 1
                              )
                            }
                            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold cursor-pointer"
                          >
                            Next Topic <ArrowRight className="w-3.5 h-3.5" />
                          </button>
                        ) : (
                          <button
                            type="button"
                            onClick={() => startFinalTest()}
                            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-xs font-semibold cursor-pointer"
                          >
                            <ClipboardCheck className="w-4 h-4" /> Take Final Test
                          </button>
                        )
                      ) : (
                        <button
                          type="button"
                          disabled={completing || readCountdown > 0}
                          onClick={() => completeLesson(activeLesson.id)}
                          className="inline-flex items-center gap-1.5 px-4 py-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-xs font-semibold disabled:opacity-50 cursor-pointer"
                        >
                          <CheckCircle2 className="w-4 h-4" />
                          {completing
                            ? "Saving..."
                            : readCountdown > 0
                            ? `Reading (${readCountdown}s)`
                            : activeLessonIndex + 1 < orderedLessons.length
                            ? "Mark Read & Next Topic →"
                            : "Complete Topics & Unlock Test →"}
                        </button>
                      )}
                    </div>
                  </>
                )
              ) : (
                <p className="text-sm text-[var(--text-secondary)]">
                  Select a topic from the syllabus to start reading.
                </p>
              )}
            </section>
          </div>
        </div>
      ) : (
        /* COURSE CATALOG */
        <div className="space-y-6">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div>
              <h1 className="text-2xl font-bold">Courses</h1>
              <p className="text-xs text-[var(--text-secondary)] mt-0.5">
                Read every topic step by step, pass the Final Test (70%+), and earn your verified
                Course Certificate.
              </p>
            </div>
            <div className="flex gap-2">
              <div className="relative">
                <Search className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-2.5" />
                <input
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  onKeyDown={(e) => e.key === "Enter" && load(search)}
                  placeholder="Search courses..."
                  className="pl-9 pr-3 py-2 rounded-xl bg-[var(--bg-secondary)] border border-[var(--border-color)] text-sm"
                />
              </div>
              <button
                onClick={() => load(search)}
                className="px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-sm font-medium cursor-pointer"
              >
                Search
              </button>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {courses.map((c) => {
              const pct = Math.min(100, Math.max(0, c.progressPercentage));
              return (
                <div
                  key={c.id}
                  className="surface-card rounded-2xl p-6 flex flex-col justify-between gap-4"
                >
                  <div className="space-y-2">
                    <div className="flex items-center justify-between text-xs text-[#06B6D4]">
                      <span>
                        {c.categoryName} • {c.difficulty}
                      </span>
                      <button
                        onClick={() => toggleBookmark(c.id)}
                        aria-label="Bookmark"
                        className="cursor-pointer"
                      >
                        <Bookmark
                          className={`w-4 h-4 ${
                            c.isBookmarked
                              ? "fill-[#F59E0B] text-[#F59E0B]"
                              : "text-[var(--text-secondary)]"
                          }`}
                        />
                      </button>
                    </div>
                    <h2 className="font-semibold text-lg">{c.title}</h2>
                    <p className="text-xs text-[var(--text-secondary)]">{c.summary}</p>
                  </div>
                  <div className="space-y-3">
                    <div className="space-y-1">
                      <div className="text-xs text-[var(--text-secondary)] flex justify-between">
                        <span>
                          {c.moduleCount} {c.moduleCount === 1 ? "Module" : "Modules"} •{" "}
                          {c.lessonCount} {c.lessonCount === 1 ? "Topic" : "Topics"}
                        </span>
                        <span className={c.isCompleted ? "text-[#10B981] font-semibold" : ""}>
                          {c.isCompleted ? "Certified" : `${pct}%`}
                        </span>
                      </div>
                      <div className="h-1.5 w-full rounded-full bg-[var(--bg-elevated)] overflow-hidden">
                        <div
                          className="h-full bg-gradient-to-r from-[#7C3AED] to-[#06B6D4]"
                          style={{ width: `${pct}%` }}
                        />
                      </div>
                    </div>
                    <div className="flex gap-2">
                      <button
                        onClick={() => openCourse(c.id)}
                        className="flex-1 py-2 rounded-xl border border-[var(--border-color)] text-xs font-semibold hover:bg-[var(--bg-elevated)] cursor-pointer"
                      >
                        {c.isEnrolled ? "Continue Learning" : "View Syllabus"}
                      </button>
                      {!c.isEnrolled && (
                        <button
                          onClick={() => enroll(c.id)}
                          className="flex-1 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold cursor-pointer"
                        >
                          Enroll Free
                        </button>
                      )}
                    </div>
                  </div>
                </div>
              );
            })}
          </div>
        </div>
      )}
    </DashboardShell>
  );
}
