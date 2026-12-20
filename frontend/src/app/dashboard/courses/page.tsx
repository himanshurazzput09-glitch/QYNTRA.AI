"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import { Bookmark, CheckCircle2, Search } from "lucide-react";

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

interface CourseDetail {
  id: string;
  title: string;
  description: string;
  progressPercentage: number;
  modules: {
    id: string;
    title: string;
    lessons: { id: string; title: string; content: string; durationMinutes: number; isCompleted: boolean }[];
  }[];
}

export default function CoursesPage() {
  const { showToast } = useToast();
  const [courses, setCourses] = useState<Course[]>([]);
  const [search, setSearch] = useState("");
  const [detail, setDetail] = useState<CourseDetail | null>(null);
  const [loading, setLoading] = useState(true);

  const load = (q = search) => {
    apiFetch<Course[]>(`/api/courses${q ? `?search=${encodeURIComponent(q)}` : ""}`)
      .then(setCourses)
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(""); }, []);

  const openCourse = async (id: string) => {
    try {
      const d = await apiFetch<CourseDetail>(`/api/courses/${id}`);
      setDetail(d);
    } catch (e) {
      showToast(e instanceof Error ? e.message : "Failed to load course", "error");
    }
  };

  const enroll = async (id: string) => {
    await apiFetch(`/api/courses/${id}/enroll`, { method: "POST" });
    showToast("Enrolled in course!", "success");
    load();
    openCourse(id);
  };

  const toggleBookmark = async (id: string) => {
    await apiFetch(`/api/courses/${id}/bookmark`, { method: "POST" });
    load();
  };

  const completeLesson = async (courseId: string, lessonId: string) => {
    const res = await apiFetch<{ progressPercentage: number; isCompleted: boolean }>(`/api/courses/${courseId}/lessons/${lessonId}/complete`, { method: "POST" });
    showToast(res.isCompleted ? "Course completed! Certificate issued." : `Progress: ${res.progressPercentage}%`, "success");
    openCourse(courseId);
    load();
  };

  return (
    <DashboardShell>
      {loading ? (
        <LoadingSkeleton rows={3} />
      ) : detail ? (
        <div className="space-y-6">
          <div className="flex items-center justify-between">
            <div>
              <h1 className="text-2xl font-bold">{detail.title}</h1>
              <p className="text-sm text-[#06B6D4] mt-1">Progress: {detail.progressPercentage}%</p>
            </div>
            <button onClick={() => setDetail(null)} className="px-4 py-2 rounded-xl border border-[var(--border-color)] text-sm">
              Back to Courses
            </button>
          </div>

          <p className="text-sm text-[var(--text-secondary)] surface-card rounded-2xl p-5">{detail.description}</p>

          <div className="space-y-4">
            {detail.modules.map((m) => (
              <div key={m.id} className="surface-card rounded-2xl p-5 space-y-3">
                <h2 className="font-semibold text-base">{m.title}</h2>
                <div className="space-y-2">
                  {m.lessons.map((l) => (
                    <div key={l.id} className="p-3.5 rounded-xl bg-[var(--bg-elevated)] flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                      <div>
                        <div className="font-medium text-sm">{l.title} <span className="text-xs text-[var(--text-secondary)]">({l.durationMinutes}m)</span></div>
                        <p className="text-xs text-[var(--text-secondary)] mt-1">{l.content}</p>
                      </div>
                      {l.isCompleted ? (
                        <span className="inline-flex items-center gap-1 text-xs text-[#10B981] font-semibold shrink-0">
                          <CheckCircle2 className="w-4 h-4" /> Completed
                        </span>
                      ) : (
                        <button
                          onClick={() => completeLesson(detail.id, l.id)}
                          className="px-3 py-1.5 rounded-lg bg-[#7C3AED] text-white text-xs font-semibold shrink-0"
                        >
                          Mark Complete
                        </button>
                      )}
                    </div>
                  ))}
                </div>
              </div>
            ))}
          </div>
        </div>
      ) : (
        <div className="space-y-6">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <h1 className="text-2xl font-bold">Courses</h1>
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
              <button onClick={() => load(search)} className="px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-sm font-medium">
                Search
              </button>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {courses.map((c) => (
              <div key={c.id} className="surface-card rounded-2xl p-6 flex flex-col justify-between gap-4">
                <div className="space-y-2">
                  <div className="flex items-center justify-between text-xs text-[#06B6D4]">
                    <span>{c.categoryName} • {c.difficulty}</span>
                    <button onClick={() => toggleBookmark(c.id)} aria-label="Bookmark">
                      <Bookmark className={`w-4 h-4 ${c.isBookmarked ? "fill-[#F59E0B] text-[#F59E0B]" : "text-[var(--text-secondary)]"}`} />
                    </button>
                  </div>
                  <h2 className="font-semibold text-lg">{c.title}</h2>
                  <p className="text-xs text-[var(--text-secondary)]">{c.summary}</p>
                </div>
                <div className="space-y-3">
                  <div className="text-xs text-[var(--text-secondary)] flex justify-between">
                    <span>
                      {c.moduleCount} {c.moduleCount === 1 ? "Module" : "Modules"} • {c.lessonCount} {c.lessonCount === 1 ? "Lesson" : "Lessons"}
                    </span>
                    <span>{c.progressPercentage}%</span>
                  </div>
                  <div className="flex gap-2">
                    <button onClick={() => openCourse(c.id)} className="flex-1 py-2 rounded-xl border border-[var(--border-color)] text-xs font-semibold hover:bg-[var(--bg-elevated)]">
                      View Details
                    </button>
                    {!c.isEnrolled && (
                      <button onClick={() => enroll(c.id)} className="flex-1 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold">
                        Enroll
                      </button>
                    )}
                  </div>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}
    </DashboardShell>
  );
}
