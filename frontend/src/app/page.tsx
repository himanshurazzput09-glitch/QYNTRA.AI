"use client";

import React, { useState } from "react";
import Link from "next/link";
import { motion, AnimatePresence } from "framer-motion";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import {
  ArrowRight,
  Award,
  BarChart3,
  Brain,
  Briefcase,
  CheckCircle2,
  ChevronDown,
  Cloud,
  Code2,
  Compass,
  Database,
  Layout,
  LineChart,
  Lock,
  QrCode,
  ShieldCheck,
  Sparkles,
  TrendingUp,
  Users,
  Video,
} from "lucide-react";

const skillGroups = [
  {
    id: "engineering",
    label: "Software & Web",
    icon: Code2,
    skills: ["C#", "Java", "Python", "JavaScript", "TypeScript", "C++", "React.js", "Next.js", "Angular", "ASP.NET Core", "Node.js", "Tailwind CSS"],
  },
  {
    id: "ai-data",
    label: "AI & Data Analytics",
    icon: LineChart,
    skills: ["Data Analysis", "Power BI", "Tableau", "Excel", "Statistics", "Machine Learning", "Deep Learning", "Generative AI", "LLMs & RAG", "Prompt Engineering", "NLP", "Computer Vision"],
  },
  {
    id: "cloud-sec",
    label: "Cloud, DevOps & Sec",
    icon: Cloud,
    skills: ["AWS", "Microsoft Azure", "Google Cloud", "Docker", "Kubernetes", "CI/CD", "Linux", "Cybersecurity", "OWASP", "Ethical Hacking", "Networking", "System Design"],
  },
  {
    id: "db-cs",
    label: "Database & CS Core",
    icon: Database,
    skills: ["SQL Server", "MySQL", "PostgreSQL", "MongoDB", "Data Structures", "Algorithms", "Operating Systems", "DBMS", "Git & GitHub", "REST APIs", "Testing & QA", "Playwright"],
  },
  {
    id: "business",
    label: "Business & Non-IT",
    icon: Users,
    skills: ["HR & Recruitment", "Product Management", "Project Management", "Digital Marketing", "SEO & Ads", "Sales & BDE", "UI/UX Design", "Figma", "Finance & Accounting", "Banking", "Operations", "Communication"],
  },
];

const faqs = [
  {
    q: "How does QYNTRA AI evaluate my skills?",
    a: "Choose any IT or Non-IT skill and start a curated or Gemini AI-generated assessment featuring MCQs, True/False, and Short-Answer questions. Every attempt delivers topic-wise accuracy and concrete weak-area feedback.",
  },
  {
    q: "How does the Universal AI Video Interview work?",
    a: "Search from 152+ job roles or paste your own job description. Practice in a live video-interview interface with microphone input, face presence checks, spoken feedback, and strict correction when an answer is wrong or incomplete.",
  },
  {
    q: "How do 3–12 Month Virtual Internships unlock certificates?",
    a: "Your Internship Completion Certificate stays strictly locked until you complete all 4 milestones: passing the skill assessment, getting a coding challenge Accepted, finishing the AI interview, and submitting your capstone project.",
  },
  {
    q: "Are the certificates genuinely verifiable?",
    a: "Yes. Every Course and Internship PDF certificate has a unique ID, founder signature, and scannable QR code that opens the public Verify Certificate page.",
  },
];

const previewTabs = [
  {
    id: "assessment",
    label: "Skill Matrix",
    icon: Brain,
  },
  {
    id: "interview",
    label: "AI Interview",
    icon: Video,
  },
  {
    id: "certificate",
    label: "QR Credential",
    icon: QrCode,
  },
] as const;

export default function HomePage() {
  const [activeTab, setActiveTab] = useState<(typeof previewTabs)[number]["id"]>("assessment");
  const [activeSkillGroup, setActiveSkillGroup] = useState(skillGroups[0].id);
  const [openFaq, setOpenFaq] = useState<number | null>(0);

  const currentSkillGroup = skillGroups.find((g) => g.id === activeSkillGroup) || skillGroups[0];

  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />

      <main className="flex-1">
        {/* 1. SPLIT HERO SECTION */}
        <section className="relative overflow-hidden border-b border-[var(--border-color)]">
          {/* Background glow & subtle dot grid */}
          <div className="absolute inset-0 pointer-events-none bg-[radial-gradient(ellipse_at_top_left,_rgba(124,58,237,0.18),transparent_50%),radial-gradient(ellipse_at_bottom_right,_rgba(6,182,212,0.14),transparent_50%)]" />
          <div
            className="absolute inset-0 pointer-events-none opacity-[0.04] dark:opacity-[0.07]"
            style={{
              backgroundImage: "radial-gradient(currentColor 1px, transparent 1px)",
              backgroundSize: "24px 24px",
            }}
          />

          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-16 sm:py-22 lg:py-24 relative grid grid-cols-1 lg:grid-cols-12 gap-12 lg:gap-10 items-center">
            {/* Left Copy */}
            <div className="lg:col-span-6 space-y-6 text-center lg:text-left">
              <div className="inline-flex items-center gap-2 px-3.5 py-1.5 rounded-full border border-[#7C3AED]/30 bg-[#7C3AED]/10 text-xs font-semibold text-[#7C3AED] dark:text-[#06B6D4]">
                <Sparkles className="w-3.5 h-3.5" />
                Universal AI Career &amp; Skill Platform
              </div>

              <h1 className="text-4xl sm:text-5xl xl:text-6xl font-bold tracking-tight leading-[1.08]">
                Assess, Practice &amp;{" "}
                <span className="bg-gradient-to-r from-[#7C3AED] via-[#8B5CF6] to-[#06B6D4] bg-clip-text text-transparent">
                  Prove Every Skill
                </span>{" "}
                with AI
              </h1>

              <p className="text-base sm:text-lg text-[var(--text-secondary)] max-w-xl mx-auto lg:mx-0 leading-relaxed">
                Master 14 IT &amp; Non-IT domains with AI skill assessments, a multi-language coding arena, 152+ role video interviews, 3–12 month virtual internships, and QR-verified certificates.
              </p>

              <div className="flex flex-col sm:flex-row items-center justify-center lg:justify-start gap-3.5 pt-1">
                <Link
                  href="/register"
                  className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-7 py-3.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#6D28D9] hover:from-[#6D28D9] hover:to-[#5B21B6] text-white font-semibold text-sm shadow-lg shadow-[#7C3AED]/25 transition-all"
                >
                  Start Free Assessment
                  <ArrowRight className="w-4 h-4" />
                </Link>
                <Link
                  href="/features"
                  className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-7 py-3.5 rounded-xl bg-[var(--bg-secondary)] border border-[var(--border-color)] text-[var(--text-primary)] hover:border-[#06B6D4] font-semibold text-sm transition-all"
                >
                  Explore Platform
                </Link>
              </div>

              <div className="flex flex-wrap items-center justify-center lg:justify-start gap-x-5 gap-y-2 pt-2 text-xs text-[var(--text-secondary)]">
                <span className="inline-flex items-center gap-1.5">
                  <CheckCircle2 className="w-3.5 h-3.5 text-[#10B981]" /> Free to start
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <CheckCircle2 className="w-3.5 h-3.5 text-[#10B981]" /> 152+ Interview Roles
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <CheckCircle2 className="w-3.5 h-3.5 text-[#10B981]" /> QR-Verified PDF Certificates
                </span>
              </div>
            </div>

            {/* Right Interactive AI Workspace Showcase */}
            <div className="lg:col-span-6">
              <div className="relative">
                <div className="absolute -inset-2 rounded-3xl bg-gradient-to-tr from-[#7C3AED]/20 via-transparent to-[#06B6D4]/20 blur-2xl pointer-events-none" />
                <div className="relative surface-card rounded-3xl p-5 sm:p-6 shadow-2xl shadow-black/10 dark:shadow-black/40 border border-[var(--border-color)]">
                  {/* Window Header + Tabs */}
                  <div className="flex flex-wrap items-center justify-between gap-3 pb-4 border-b border-[var(--border-color)]">
                    <div className="flex items-center gap-2">
                      <span className="w-2.5 h-2.5 rounded-full bg-rose-400" />
                      <span className="w-2.5 h-2.5 rounded-full bg-amber-400" />
                      <span className="w-2.5 h-2.5 rounded-full bg-emerald-400" />
                      <span className="ml-2 text-xs font-medium text-[var(--text-secondary)]">
                        QYNTRA AI Workspace
                      </span>
                    </div>

                    <div className="inline-flex p-1 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)]">
                      {previewTabs.map((tab) => {
                        const active = activeTab === tab.id;
                        return (
                          <button
                            key={tab.id}
                            type="button"
                            onClick={() => setActiveTab(tab.id)}
                            className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg text-[11px] font-semibold transition-all cursor-pointer ${
                              active
                                ? "bg-[#7C3AED] text-white shadow-sm"
                                : "text-[var(--text-secondary)] hover:text-[var(--text-primary)]"
                            }`}
                          >
                            <tab.icon className="w-3 h-3" />
                            {tab.label}
                          </button>
                        );
                      })}
                    </div>
                  </div>

                  {/* Animated Tab Body */}
                  <div className="pt-5 min-h-[280px]">
                    <AnimatePresence mode="wait">
                      {activeTab === "assessment" && (
                        <motion.div
                          key="assessment"
                          initial={{ opacity: 0, y: 8 }}
                          animate={{ opacity: 1, y: 0 }}
                          exit={{ opacity: 0, y: -6 }}
                          transition={{ duration: 0.2 }}
                          className="space-y-4"
                        >
                          <div className="flex items-center justify-between">
                            <div>
                              <div className="text-xs text-[#06B6D4] font-semibold uppercase tracking-wider">
                                Diagnostic Report
                              </div>
                              <div className="text-lg font-bold mt-0.5">Full Stack &amp; AI Readiness</div>
                            </div>
                            <div className="text-right">
                              <div className="text-2xl font-extrabold text-[#10B981]">88%</div>
                              <div className="text-[11px] text-[var(--text-secondary)]">Overall Score</div>
                            </div>
                          </div>

                          <div className="space-y-3 pt-1">
                            {[
                              { skill: "ASP.NET Core & Web API", pct: 92, color: "bg-[#7C3AED]" },
                              { skill: "React.js & Next.js", pct: 86, color: "bg-[#06B6D4]" },
                              { skill: "SQL Server & Query Tuning", pct: 94, color: "bg-[#10B981]" },
                              { skill: "System Design & DSA", pct: 74, color: "bg-[#F59E0B]" },
                            ].map((item) => (
                              <div key={item.skill} className="space-y-1.5">
                                <div className="flex justify-between text-xs font-medium">
                                  <span>{item.skill}</span>
                                  <span className="text-[var(--text-secondary)]">{item.pct}%</span>
                                </div>
                                <div className="h-2 rounded-full bg-[var(--bg-elevated)] overflow-hidden">
                                  <motion.div
                                    initial={{ width: 0 }}
                                    animate={{ width: `${item.pct}%` }}
                                    transition={{ duration: 0.6, ease: "easeOut" }}
                                    className={`h-full rounded-full ${item.color}`}
                                  />
                                </div>
                              </div>
                            ))}
                          </div>

                          <div className="p-3 rounded-xl bg-[#7C3AED]/10 border border-[#7C3AED]/20 text-xs flex items-start gap-2.5">
                            <Sparkles className="w-4 h-4 text-[#7C3AED] shrink-0 mt-0.5" />
                            <span className="text-[var(--text-primary)]">
                              <strong>AI Next Step:</strong> Practice 2 Sliding Window challenges and take the System Design mock interview to cross 90%.
                            </span>
                          </div>
                        </motion.div>
                      )}

                      {activeTab === "interview" && (
                        <motion.div
                          key="interview"
                          initial={{ opacity: 0, y: 8 }}
                          animate={{ opacity: 1, y: 0 }}
                          exit={{ opacity: 0, y: -6 }}
                          transition={{ duration: 0.2 }}
                          className="space-y-4"
                        >
                          <div className="flex items-center justify-between">
                            <div className="flex items-center gap-2">
                              <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-rose-500/15 text-rose-500 text-[11px] font-semibold">
                                <span className="w-1.5 h-1.5 rounded-full bg-rose-500 animate-pulse" />
                                Live AI Interview
                              </span>
                              <span className="text-xs text-[var(--text-secondary)]">Data Analyst • Intermediate</span>
                            </div>
                            <span className="text-xs font-mono text-[#06B6D4]">152+ Roles</span>
                          </div>

                          <div className="p-4 rounded-2xl bg-[var(--bg-elevated)] border border-[var(--border-color)] space-y-2">
                            <div className="text-[11px] font-semibold text-[#7C3AED]">AI INTERVIEWER</div>
                            <p className="text-sm font-medium leading-relaxed">
                              “How would you identify and remove duplicate rows in SQL Server while keeping only the latest record per customer?”
                            </p>
                          </div>

                          <div className="p-4 rounded-2xl bg-[#10B981]/10 border border-[#10B981]/25 space-y-2">
                            <div className="flex items-center justify-between">
                              <span className="text-[11px] font-semibold text-[#10B981]">INSTANT AI EVALUATION</span>
                              <span className="text-xs font-bold text-[#10B981]">8.5 / 10</span>
                            </div>
                            <p className="text-xs text-[var(--text-secondary)] leading-relaxed">
                              Strong mention of <code className="text-[var(--text-primary)]">ROW_NUMBER() OVER (PARTITION BY ...)</code> inside a CTE. Tip: also explain indexing on the partition key for large tables.
                            </p>
                          </div>
                        </motion.div>
                      )}

                      {activeTab === "certificate" && (
                        <motion.div
                          key="certificate"
                          initial={{ opacity: 0, y: 8 }}
                          animate={{ opacity: 1, y: 0 }}
                          exit={{ opacity: 0, y: -6 }}
                          transition={{ duration: 0.2 }}
                          className="space-y-4"
                        >
                          <div className="rounded-2xl border border-[#7C3AED]/30 bg-gradient-to-br from-[#0F172A] to-[#1E293B] text-white p-5 space-y-4">
                            <div className="flex items-center justify-between">
                              <div className="flex items-center gap-2">
                                <Award className="w-5 h-5 text-[#F59E0B]" />
                                <span className="text-xs font-bold tracking-wider uppercase text-[#F59E0B]">
                                  Verified Certificate
                                </span>
                              </div>
                              <span className="text-[10px] font-mono px-2 py-0.5 rounded-full bg-white/10 text-cyan-300">
                                QYN-INT-6M
                              </span>
                            </div>

                            <div>
                              <div className="text-[11px] text-slate-400">Awarded upon 100% milestone completion</div>
                              <div className="text-lg font-bold mt-0.5">Python &amp; AI Engineering Internship</div>
                              <div className="text-xs text-slate-300 mt-1">Duration: 6 Months (180 Days) • Capstone Verified</div>
                            </div>

                            <div className="flex items-center justify-between pt-3 border-t border-white/10">
                              <div className="flex items-center gap-2.5">
                                <div className="w-10 h-10 rounded-lg bg-white text-slate-900 flex items-center justify-center">
                                  <QrCode className="w-6 h-6" />
                                </div>
                                <div>
                                  <div className="text-[10px] text-slate-400 uppercase tracking-wide">Scan to Verify</div>
                                  <div className="text-xs font-semibold text-cyan-300">Public Authenticity Check</div>
                                </div>
                              </div>
                              <div className="text-right">
                                <div className="text-xs font-semibold">Himanshu Kumar Singh</div>
                                <div className="text-[10px] text-slate-400">CEO &amp; Founder, QYNTRA AI</div>
                              </div>
                            </div>
                          </div>

                          <div className="flex items-center justify-between text-xs px-1">
                            <span className="text-[var(--text-secondary)]">Strict 4-milestone unlock gate</span>
                            <Link href="/verify-certificate" className="font-semibold text-[#06B6D4] hover:underline">
                              Try Verify Page →
                            </Link>
                          </div>
                        </motion.div>
                      )}
                    </AnimatePresence>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </section>

        {/* 2. PLATFORM STATS BAR */}
        <section className="bg-[var(--bg-secondary)] border-b border-[var(--border-color)] py-9">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-2 lg:grid-cols-4 gap-8">
            {[
              { value: "152+", label: "Interview Job Roles", sub: "IT & Non-IT ready" },
              { value: "14", label: "Skill Categories", sub: "Tech, AI, Data & Business" },
              { value: "3–12 mo", label: "Virtual Internships", sub: "Milestone-locked proof" },
              { value: "QR + PDF", label: "Verified Certificates", sub: "Instant public check" },
            ].map((stat) => (
              <div key={stat.label} className="text-center lg:text-left lg:pl-4 lg:border-l lg:first:border-l-0 border-[var(--border-color)]">
                <div className="text-2xl sm:text-3xl font-extrabold bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] bg-clip-text text-transparent">
                  {stat.value}
                </div>
                <div className="text-sm font-semibold mt-1">{stat.label}</div>
                <div className="text-xs text-[var(--text-secondary)]">{stat.sub}</div>
              </div>
            ))}
          </div>
        </section>

        {/* 3. BENTO GRID CORE FEATURES */}
        <section className="py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="flex flex-col md:flex-row md:items-end justify-between gap-4 mb-12">
            <div className="max-w-2xl">
              <span className="text-xs font-bold uppercase tracking-wider text-[#06B6D4]">Platform Capabilities</span>
              <h2 className="text-3xl sm:text-4xl font-bold tracking-tight mt-2">
                Everything You Need to Go from Learner to Job-Ready
              </h2>
            </div>
            <Link href="/features" className="text-sm font-semibold text-[#7C3AED] hover:underline inline-flex items-center gap-1 shrink-0">
              See all features <ArrowRight className="w-4 h-4" />
            </Link>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
            {/* Feature 1 (Wide) */}
            <div className="lg:col-span-2 surface-card rounded-3xl p-7 hover:border-[#7C3AED]/40 transition-all group flex flex-col justify-between gap-6">
              <div className="space-y-3">
                <div className="w-11 h-11 rounded-xl bg-[#7C3AED]/15 text-[#7C3AED] flex items-center justify-center">
                  <Video className="w-5 h-5" />
                </div>
                <h3 className="text-xl font-bold">Universal AI Video Interview (152+ Roles)</h3>
                <p className="text-sm text-[var(--text-secondary)] max-w-xl leading-relaxed">
                  Practice real interview conversations for Software, Data Analytics, AI/ML, Cloud, HR, Finance, and Marketing — or paste any custom Job Description. Includes voice input, live presence checks, and immediate explanations whenever an answer needs correction.
                </p>
              </div>
              <div className="flex flex-wrap gap-2">
                {["Voice & Mic", "Face Presence Check", "Wrong-Answer Explanation", "Custom JD Mode"].map((tag) => (
                  <span key={tag} className="px-3 py-1 rounded-full text-xs font-medium bg-[var(--bg-elevated)] border border-[var(--border-color)]">
                    {tag}
                  </span>
                ))}
              </div>
            </div>

            {/* Feature 2 */}
            <div className="surface-card rounded-3xl p-7 hover:border-[#06B6D4]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#06B6D4]/15 text-[#06B6D4] flex items-center justify-center">
                <Brain className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">AI Skill Assessments</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Fresh, non-repeating tests with MCQs, True/False, and Short-Answer grading plus topic-wise weak-area detection.
              </p>
            </div>

            {/* Feature 3 */}
            <div className="surface-card rounded-3xl p-7 hover:border-[#10B981]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#10B981]/15 text-[#10B981] flex items-center justify-center">
                <Code2 className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">Multi-Skill Coding Arena</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Generate fresh coding problems on demand and run solutions against test cases in JavaScript, Python, and C#.
              </p>
            </div>

            {/* Feature 4 (Wide) */}
            <div className="lg:col-span-2 surface-card rounded-3xl p-7 hover:border-[#F59E0B]/40 transition-all flex flex-col justify-between gap-6">
              <div className="space-y-3">
                <div className="w-11 h-11 rounded-xl bg-[#F59E0B]/15 text-[#F59E0B] flex items-center justify-center">
                  <Briefcase className="w-5 h-5" />
                </div>
                <h3 className="text-xl font-bold">3–12 Month Virtual Internships with Locked Proof</h3>
                <p className="text-sm text-[var(--text-secondary)] max-w-xl leading-relaxed">
                  Enroll in structured career tracks across Development, Data, AI, Cloud, and Design. Your official Internship Completion Certificate stays locked until all 4 milestones — Assessment, Coding, AI Interview, and Capstone Project — reach 100%.
                </p>
              </div>
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-2.5">
                {["1. Pass Assessment", "2. Solve Coding", "3. Clear Interview", "4. Submit Capstone"].map((step) => (
                  <div key={step} className="px-3 py-2 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)] text-xs font-medium text-center">
                    {step}
                  </div>
                ))}
              </div>
            </div>

            {/* Feature 5 */}
            <div className="surface-card rounded-3xl p-7 hover:border-[#7C3AED]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#7C3AED]/15 text-[#7C3AED] flex items-center justify-center">
                <Compass className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">Adaptive Learning Roadmaps</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Generate week-by-week plans aligned with your target role, current level, daily study minutes, and weak topics.
              </p>
            </div>

            {/* Feature 6 */}
            <div className="surface-card rounded-3xl p-7 hover:border-[#06B6D4]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#06B6D4]/15 text-[#06B6D4] flex items-center justify-center">
                <BarChart3 className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">Real Performance Analytics</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Track genuine weekly activity, topic mastery, learning streaks, coding solves, and AI-generated readiness reports.
              </p>
            </div>

            {/* Feature 7 */}
            <div className="surface-card rounded-3xl p-7 hover:border-[#10B981]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#10B981]/15 text-[#10B981] flex items-center justify-center">
                <ShieldCheck className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">QR-Verified Certificates</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Download print-ready Course and Internship PDF certificates with scannable QR codes linked to live verification.
              </p>
            </div>
          </div>
        </section>

        {/* 4. INTERACTIVE SKILLS & CATEGORIES EXPLORER */}
        <section className="py-20 bg-[var(--bg-secondary)] border-y border-[var(--border-color)]">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="text-center max-w-2xl mx-auto mb-10">
              <span className="text-xs font-bold uppercase tracking-wider text-[#7C3AED]">Explore 14 Categories</span>
              <h2 className="text-3xl sm:text-4xl font-bold tracking-tight mt-2">
                Built for IT, AI, Data &amp; Non-IT Careers
              </h2>
              <p className="text-sm sm:text-base text-[var(--text-secondary)] mt-3">
                Select a domain to explore the skills covered across assessments, courses, coding, and mock interviews.
              </p>
            </div>

            {/* Category Tabs */}
            <div className="flex flex-wrap justify-center gap-2.5 mb-8">
              {skillGroups.map((group) => {
                const active = group.id === activeSkillGroup;
                return (
                  <button
                    key={group.id}
                    type="button"
                    onClick={() => setActiveSkillGroup(group.id)}
                    className={`inline-flex items-center gap-2 px-4 py-2.5 rounded-xl text-sm font-semibold border transition-all cursor-pointer ${
                      active
                        ? "bg-[#7C3AED] text-white border-[#7C3AED] shadow-md shadow-[#7C3AED]/20"
                        : "bg-[var(--bg-primary)] border-[var(--border-color)] text-[var(--text-secondary)] hover:text-[var(--text-primary)] hover:border-[#06B6D4]/60"
                    }`}
                  >
                    <group.icon className="w-4 h-4" />
                    {group.label}
                  </button>
                );
              })}
            </div>

            {/* Skills Cloud */}
            <AnimatePresence mode="wait">
              <motion.div
                key={currentSkillGroup.id}
                initial={{ opacity: 0, y: 8 }}
                animate={{ opacity: 1, y: 0 }}
                exit={{ opacity: 0, y: -6 }}
                transition={{ duration: 0.2 }}
                className="surface-card rounded-3xl p-6 sm:p-8 max-w-5xl mx-auto"
              >
                <div className="flex flex-wrap justify-center gap-3">
                  {currentSkillGroup.skills.map((skill) => (
                    <span
                      key={skill}
                      className="px-4 py-2 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)] text-sm font-medium hover:border-[#7C3AED]/50 hover:text-[#7C3AED] dark:hover:text-[#06B6D4] transition-colors"
                    >
                      {skill}
                    </span>
                  ))}
                </div>
              </motion.div>
            </AnimatePresence>
          </div>
        </section>

        {/* 5. HOW IT WORKS */}
        <section className="py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="text-center max-w-2xl mx-auto mb-14">
            <span className="text-xs font-bold uppercase tracking-wider text-[#06B6D4]">Simple 4-Step Loop</span>
            <h2 className="text-3xl sm:text-4xl font-bold tracking-tight mt-2">How QYNTRA AI Works</h2>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
            {[
              { step: "01", icon: Layout, title: "Pick Your Goal", desc: "Choose from 14 skill domains and 152+ career roles tailored to your target job." },
              { step: "02", icon: Brain, title: "Assess & Practice", desc: "Take fresh AI tests, solve coding challenges, and face voice-enabled mock interviews." },
              { step: "03", icon: TrendingUp, title: "Close Every Gap", desc: "Follow your personalized roadmap and track real weekly progress in Analytics." },
              { step: "04", icon: Award, title: "Earn Verified Proof", desc: "Unlock downloadable QR-verified Course and Internship completion certificates." },
            ].map((item) => (
              <div key={item.step} className="surface-card rounded-3xl p-6 relative overflow-hidden">
                <div className="flex items-center justify-between mb-4">
                  <div className="w-10 h-10 rounded-xl bg-[#7C3AED]/12 text-[#7C3AED] flex items-center justify-center">
                    <item.icon className="w-5 h-5" />
                  </div>
                  <span className="text-2xl font-extrabold text-[var(--border-color)]">{item.step}</span>
                </div>
                <h3 className="font-bold text-base mb-2">{item.title}</h3>
                <p className="text-sm text-[var(--text-secondary)] leading-relaxed">{item.desc}</p>
              </div>
            ))}
          </div>
        </section>

        {/* 6. TESTIMONIALS */}
        <section className="py-20 bg-[var(--bg-secondary)] border-y border-[var(--border-color)]">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="text-center max-w-2xl mx-auto mb-12">
              <span className="text-xs font-bold uppercase tracking-wider text-[#10B981]">Learner Stories</span>
              <h2 className="text-3xl sm:text-4xl font-bold tracking-tight mt-2">
                Trusted by Students &amp; Engineers
              </h2>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
              {[
                {
                  initials: "AV",
                  color: "from-[#7C3AED] to-[#6366F1]",
                  name: "Ananya Verma",
                  role: "CS Graduate • .NET Developer",
                  quote: "The AI assessment pinpointed my weak spots in EF Core and async/await in 15 minutes. My roadmap got me interview-ready fast.",
                },
                {
                  initials: "KN",
                  color: "from-[#06B6D4] to-[#0284C7]",
                  name: "Karthik Nair",
                  role: "Frontend Engineer",
                  quote: "Practicing with the AI Video Interviewer forced me to explain React trade-offs clearly instead of giving half-baked answers.",
                },
                {
                  initials: "PD",
                  color: "from-[#10B981] to-[#059669]",
                  name: "Priya Deshmukh",
                  role: "Data Analytics Intern",
                  quote: "Having milestone-locked internships with real QR-verified certificates makes my portfolio stand out to recruiters.",
                },
              ].map((t) => (
                <div key={t.name} className="surface-card rounded-3xl p-6 flex flex-col justify-between gap-5">
                  <p className="text-sm text-[var(--text-secondary)] leading-relaxed">“{t.quote}”</p>
                  <div className="flex items-center gap-3">
                    <div className={`w-10 h-10 rounded-full bg-gradient-to-br ${t.color} text-white text-xs font-bold flex items-center justify-center shrink-0`}>
                      {t.initials}
                    </div>
                    <div>
                      <div className="font-semibold text-sm">{t.name}</div>
                      <div className="text-xs text-[#06B6D4]">{t.role}</div>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </section>

        {/* 7. INTERACTIVE FAQ ACCORDION */}
        <section className="py-20 max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="text-center mb-10">
            <span className="text-xs font-bold uppercase tracking-wider text-[#7C3AED]">Got Questions?</span>
            <h2 className="text-3xl font-bold tracking-tight mt-2">Frequently Asked Questions</h2>
          </div>

          <div className="space-y-3">
            {faqs.map((f, idx) => {
              const isOpen = openFaq === idx;
              return (
                <div key={f.q} className="surface-card rounded-2xl overflow-hidden">
                  <button
                    type="button"
                    onClick={() => setOpenFaq(isOpen ? null : idx)}
                    className="w-full px-6 py-4 flex items-center justify-between gap-4 text-left font-semibold text-sm sm:text-base cursor-pointer"
                  >
                    <span>{f.q}</span>
                    <ChevronDown
                      className={`w-4 h-4 text-[var(--text-secondary)] shrink-0 transition-transform duration-200 ${
                        isOpen ? "rotate-180 text-[#7C3AED]" : ""
                      }`}
                    />
                  </button>
                  <AnimatePresence initial={false}>
                    {isOpen && (
                      <motion.div
                        initial={{ height: 0, opacity: 0 }}
                        animate={{ height: "auto", opacity: 1 }}
                        exit={{ height: 0, opacity: 0 }}
                        transition={{ duration: 0.2 }}
                        className="overflow-hidden"
                      >
                        <p className="px-6 pb-5 text-sm text-[var(--text-secondary)] leading-relaxed">
                          {f.a}
                        </p>
                      </motion.div>
                    )}
                  </AnimatePresence>
                </div>
              );
            })}
          </div>
        </section>

        {/* 8. FINAL CTA BANNER */}
        <section className="pb-20 px-4 sm:px-6 lg:px-8">
          <div className="max-w-7xl mx-auto rounded-3xl bg-gradient-to-r from-[#0F172A] via-[#1E1B4B] to-[#083344] text-white p-8 sm:p-14 text-center relative overflow-hidden border border-white/10">
            <div className="absolute inset-0 pointer-events-none bg-[radial-gradient(circle_at_top_right,_rgba(6,182,212,0.28),transparent_50%),radial-gradient(circle_at_bottom_left,_rgba(124,58,237,0.35),transparent_55%)]" />
            <div className="relative max-w-2xl mx-auto space-y-5">
              <div className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-white/10 border border-white/15 text-xs font-semibold text-cyan-300">
                <Lock className="w-3.5 h-3.5" /> Verified Proof • Built for Your Career
              </div>
              <h2 className="text-3xl sm:text-4xl font-bold tracking-tight">
                Ready to Benchmark Your Skills &amp; Build Real Proof?
              </h2>
              <p className="text-sm sm:text-base text-slate-300 leading-relaxed">
                Create your free QYNTRA AI workspace in seconds and start your first skill assessment, mock interview, or virtual internship today.
              </p>
              <div className="flex flex-col sm:flex-row items-center justify-center gap-3.5 pt-2">
                <Link
                  href="/register"
                  className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-7 py-3.5 rounded-xl bg-white text-slate-900 hover:bg-slate-100 font-bold text-sm transition-colors"
                >
                  Create Free Account
                  <ArrowRight className="w-4 h-4" />
                </Link>
                <Link
                  href="/verify-certificate"
                  className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-7 py-3.5 rounded-xl bg-white/10 hover:bg-white/15 border border-white/20 text-white font-semibold text-sm transition-colors"
                >
                  <QrCode className="w-4 h-4" />
                  Verify a Certificate
                </Link>
              </div>
            </div>
          </div>
        </section>
      </main>

      <Footer />
    </div>
  );
}
