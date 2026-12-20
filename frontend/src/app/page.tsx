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
  Megaphone,
  Palette,
  QrCode,
  ShieldCheck,
  Sparkles,
  TrendingUp,
  Users,
  Video,
  Wallet,
} from "lucide-react";

type RoleProfile = {
  id: string;
  label: string;
  domain: string;
  score: number;
  icon: React.ComponentType<{ className?: string }>;
  metrics: { name: string; pct: number; color: string }[];
  aiTip: string;
  interviewRole: string;
  interviewQ: string;
  interviewScore: string;
  interviewFeedback: string;
  certTitle: string;
  certDuration: string;
  certCode: string;
};

const roleProfiles: RoleProfile[] = [
  {
    id: "data",
    label: "Data Analyst",
    domain: "Data & BI",
    score: 86,
    icon: LineChart,
    metrics: [
      { name: "SQL & Data Cleaning", pct: 91, color: "bg-[#7C3AED]" },
      { name: "Power BI & Dashboards", pct: 88, color: "bg-[#06B6D4]" },
      { name: "Excel & Business KPIs", pct: 93, color: "bg-[#10B981]" },
      { name: "Statistics & Storytelling", pct: 72, color: "bg-[#F59E0B]" },
    ],
    aiTip: "Practice 2 hypothesis-testing scenarios and refine your executive dashboard storytelling to cross 90%.",
    interviewRole: "Data Analyst • Intermediate",
    interviewQ: "“Sales dropped 14% last month in one region. How would you diagnose the root cause using SQL and Power BI?”",
    interviewScore: "8.6 / 10",
    interviewFeedback: "Clear cohort breakdown by region, channel, and SKU. Tip: quantify revenue impact and mention data-quality checks first.",
    certTitle: "Data Analytics & Power BI Internship",
    certDuration: "6 Months (180 Days)",
    certCode: "QYN-INT-DA6M",
  },
  {
    id: "ai",
    label: "AI & ML",
    domain: "Artificial Intelligence",
    score: 84,
    icon: Sparkles,
    metrics: [
      { name: "Machine Learning Basics", pct: 89, color: "bg-[#7C3AED]" },
      { name: "Prompt Engineering & RAG", pct: 92, color: "bg-[#06B6D4]" },
      { name: "Python & Data Pipelines", pct: 81, color: "bg-[#10B981]" },
      { name: "Model Evaluation & Ethics", pct: 74, color: "bg-[#F59E0B]" },
    ],
    aiTip: "Review precision-recall trade-offs and hallucination mitigation strategies before your next AI mock interview.",
    interviewRole: "AI Engineer • Intermediate",
    interviewQ: "“When building a RAG chatbot for company docs, how do you reduce hallucinations and improve retrieval accuracy?”",
    interviewScore: "8.4 / 10",
    interviewFeedback: "Good coverage of chunking and hybrid search. Tip: add citation grounding and evaluation metrics like faithfulness.",
    certTitle: "Python & Generative AI Internship",
    certDuration: "6 Months (180 Days)",
    certCode: "QYN-INT-AI6M",
  },
  {
    id: "hr",
    label: "HR & Mgmt",
    domain: "People & Business",
    score: 89,
    icon: Users,
    metrics: [
      { name: "Talent Acquisition & Sourcing", pct: 94, color: "bg-[#7C3AED]" },
      { name: "Behavioral Interviewing", pct: 88, color: "bg-[#06B6D4]" },
      { name: "Employee Engagement", pct: 91, color: "bg-[#10B981]" },
      { name: "HR Analytics & Policies", pct: 79, color: "bg-[#F59E0B]" },
    ],
    aiTip: "Strengthen attrition-rate analysis and structured competency scorecards to reach executive HR readiness.",
    interviewRole: "HR Executive • Intermediate",
    interviewQ: "“How would you handle a high-performing employee who requests a sudden raise outside the annual appraisal cycle?”",
    interviewScore: "9.0 / 10",
    interviewFeedback: "Balanced empathy with market-benchmarking and retention planning. Great communication structure using STAR.",
    certTitle: "HR & Talent Management Internship",
    certDuration: "3 Months (90 Days)",
    certCode: "QYN-INT-HR3M",
  },
  {
    id: "marketing",
    label: "Marketing",
    domain: "Digital & Growth",
    score: 85,
    icon: Megaphone,
    metrics: [
      { name: "SEO & Content Strategy", pct: 90, color: "bg-[#7C3AED]" },
      { name: "Meta & Google Ads (ROI)", pct: 84, color: "bg-[#06B6D4]" },
      { name: "Social Media & Branding", pct: 92, color: "bg-[#10B981]" },
      { name: "Conversion Analytics", pct: 73, color: "bg-[#F59E0B]" },
    ],
    aiTip: "Focus on funnel attribution and A/B landing-page testing to boost your performance marketing score.",
    interviewRole: "Digital Marketing • Intermediate",
    interviewQ: "“Your ad CTR is high, but sign-ups are low. How do you diagnose and fix the campaign funnel?”",
    interviewScore: "8.5 / 10",
    interviewFeedback: "Strong landing-page message-match analysis. Tip: include mobile speed, CTA clarity, and retargeting metrics.",
    certTitle: "Digital Marketing & Growth Internship",
    certDuration: "4 Months (120 Days)",
    certCode: "QYN-INT-DM4M",
  },
  {
    id: "finance",
    label: "Finance",
    domain: "Accounting & Banking",
    score: 87,
    icon: Wallet,
    metrics: [
      { name: "Financial Statements", pct: 92, color: "bg-[#7C3AED]" },
      { name: "Budgeting & Forecasting", pct: 86, color: "bg-[#06B6D4]" },
      { name: "Excel Modeling & Ratios", pct: 90, color: "bg-[#10B981]" },
      { name: "Taxation & Audit Basics", pct: 77, color: "bg-[#F59E0B]" },
    ],
    aiTip: "Brush up on cash-flow variance analysis and GST/compliance scenarios to hit 90%+ mastery.",
    interviewRole: "Financial Analyst • Intermediate",
    interviewQ: "“A company shows rising profit on its P&L but negative operating cash flow. What could be happening?”",
    interviewScore: "8.7 / 10",
    interviewFeedback: "Accurate discussion of receivables, inventory buildup, and working capital. Crisp, recruiter-ready explanation.",
    certTitle: "Finance & Business Analysis Internship",
    certDuration: "6 Months (180 Days)",
    certCode: "QYN-INT-FN6M",
  },
  {
    id: "dev",
    label: "Software Dev",
    domain: "Engineering",
    score: 88,
    icon: Code2,
    metrics: [
      { name: "Backend & REST APIs", pct: 92, color: "bg-[#7C3AED]" },
      { name: "Frontend & UI Architecture", pct: 86, color: "bg-[#06B6D4]" },
      { name: "Databases & Optimization", pct: 94, color: "bg-[#10B981]" },
      { name: "System Design & DSA", pct: 74, color: "bg-[#F59E0B]" },
    ],
    aiTip: "Solve 2 practical problem-solving challenges and practice system trade-offs in mock interviews.",
    interviewRole: "Software Engineer • Intermediate",
    interviewQ: "“How would you design a rate limiter to protect a public API from sudden traffic spikes?”",
    interviewScore: "8.8 / 10",
    interviewFeedback: "Clean token-bucket explanation with Redis backing. Tip: mention edge-case handling and graceful 429 headers.",
    certTitle: "Full Stack Engineering Internship",
    certDuration: "6 Months (180 Days)",
    certCode: "QYN-INT-FS6M",
  },
];

const careerStrip = [
  "Data Analyst",
  "AI & ML Engineer",
  "HR Executive",
  "Financial Analyst",
  "Digital Marketer",
  "UI/UX Designer",
  "Software Developer",
  "Cloud Architect",
  "Cybersecurity Analyst",
  "Product Manager",
  "Civil & Mechanical",
  "Sales & Business Dev",
  "Banking & Audit",
  "Teaching & EdTech",
];

const skillGroups = [
  {
    id: "data-ai",
    label: "Data & AI",
    icon: LineChart,
    skills: ["Data Analysis", "Power BI", "Tableau", "Excel", "Statistics", "Business Analyst", "Machine Learning", "Generative AI", "LLMs & RAG", "Prompt Engineering", "Deep Learning", "Computer Vision"],
  },
  {
    id: "business-hr",
    label: "HR, Marketing & Sales",
    icon: Users,
    skills: ["HR & Recruitment", "Talent Acquisition", "Project Management", "Product Management", "Digital Marketing", "SEO & Content", "Google & Meta Ads", "Brand Strategy", "Sales & BDE", "Customer Success", "Operations", "Communication"],
  },
  {
    id: "finance-design",
    label: "Finance, Design & Core",
    icon: Palette,
    skills: ["Accounting", "Financial Analysis", "Banking & Insurance", "Taxation & Audit", "UI/UX Design", "Figma", "Graphic Design", "Product Design", "Civil Engineering", "Mechanical Engineering", "Electrical Engineering", "Teaching & Aptitudes"],
  },
  {
    id: "tech-cloud",
    label: "Software, Cloud & Sec",
    icon: Cloud,
    skills: ["Python", "C# & .NET", "Java", "JavaScript", "TypeScript", "React.js & Next.js", "AWS & Azure", "Docker & Kubernetes", "Cybersecurity", "OWASP", "System Design", "Testing & QA"],
  },
  {
    id: "db-cs",
    label: "Databases & Analytics",
    icon: Database,
    skills: ["SQL Server", "MySQL", "PostgreSQL", "MongoDB", "Data Engineering", "ETL & Warehousing", "Data Visualization", "Data Structures", "Algorithms", "REST APIs", "Git & GitHub", "DBMS"],
  },
];

const faqs = [
  {
    q: "Is QYNTRA AI only for software developers?",
    a: "No! QYNTRA AI is built for every career stream — Data Analytics, AI & ML, HR, Digital Marketing, Finance, Banking, UI/UX Design, Civil/Mechanical/Electrical Engineering, Sales, Teaching, and Software Development.",
  },
  {
    q: "How does the Universal AI Video Interview work?",
    a: "Pick from 152+ job roles or paste any custom job description. Practice with microphone voice input, live camera presence checks, spoken feedback, and immediate explanations whenever an answer needs improvement.",
  },
  {
    q: "How do 3–12 Month Virtual Internships work?",
    a: "Select your career domain and duration (3, 6, or 12 months). Your Internship Completion Certificate stays locked until you genuinely complete all 4 milestones: Skill Assessment, Practical Task, AI Interview, and Capstone Project.",
  },
  {
    q: "Can recruiters verify my QYNTRA AI certificates?",
    a: "Yes. Every Course and Internship PDF certificate carries a unique verification ID, founder signature, and scannable QR code linked directly to the public Verify Certificate page.",
  },
];

const previewTabs = [
  { id: "assessment", label: "Skill Report", icon: Brain },
  { id: "interview", label: "AI Interview", icon: Video },
  { id: "certificate", label: "QR Proof", icon: QrCode },
] as const;

export default function HomePage() {
  const [activeRoleId, setActiveRoleId] = useState<string>("data");
  const [activeTab, setActiveTab] = useState<(typeof previewTabs)[number]["id"]>("assessment");
  const [activeSkillGroup, setActiveSkillGroup] = useState(skillGroups[0].id);
  const [openFaq, setOpenFaq] = useState<number | null>(0);

  const currentRole = roleProfiles.find((r) => r.id === activeRoleId) || roleProfiles[0];
  const currentSkillGroup = skillGroups.find((g) => g.id === activeSkillGroup) || skillGroups[0];

  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />

      <main className="flex-1">
        {/* 1. UNIVERSAL SPLIT HERO (Fits cleanly above the fold) */}
        <section className="relative overflow-hidden border-b border-[var(--border-color)]">
          <div className="absolute inset-0 pointer-events-none bg-[radial-gradient(ellipse_at_top_left,_rgba(124,58,237,0.16),transparent_52%),radial-gradient(ellipse_at_bottom_right,_rgba(6,182,212,0.14),transparent_50%)]" />
          <div
            className="absolute inset-0 pointer-events-none opacity-[0.035] dark:opacity-[0.06]"
            style={{
              backgroundImage: "radial-gradient(currentColor 1px, transparent 1px)",
              backgroundSize: "24px 24px",
            }}
          />

          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-12 sm:py-16 lg:py-18 relative grid grid-cols-1 lg:grid-cols-12 gap-10 lg:gap-8 items-center">
            {/* Left Copy */}
            <div className="lg:col-span-5 space-y-5 text-center lg:text-left">
              <div className="inline-flex items-center gap-2 px-3.5 py-1.5 rounded-full border border-[#7C3AED]/30 bg-[#7C3AED]/10 text-xs font-semibold text-[#7C3AED] dark:text-[#06B6D4]">
                <Sparkles className="w-3.5 h-3.5" />
                One AI Platform • Every Career Path
              </div>

              <h1 className="text-4xl sm:text-5xl font-extrabold tracking-tight leading-[1.08]">
                Build Career{" "}
                <span className="bg-gradient-to-r from-[#7C3AED] via-[#8B5CF6] to-[#06B6D4] bg-clip-text text-transparent">
                  Readiness
                </span>{" "}
                for Any Role
              </h1>

              <p className="text-base text-[var(--text-secondary)] max-w-lg mx-auto lg:mx-0 leading-relaxed">
                Whether you&apos;re aiming for <strong>Data Analytics</strong>, <strong>AI</strong>, <strong>HR</strong>, <strong>Marketing</strong>, <strong>Finance</strong>, <strong>Design</strong>, or <strong>Software</strong> — assess your skills, practice live AI interviews, complete virtual internships, and earn QR-verified proof.
              </p>

              <div className="flex flex-col sm:flex-row items-center justify-center lg:justify-start gap-3 pt-1">
                <Link
                  href="/register"
                  className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-6 py-3 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#6D28D9] hover:from-[#6D28D9] hover:to-[#5B21B6] text-white font-semibold text-sm shadow-lg shadow-[#7C3AED]/25 transition-all"
                >
                  Start Free Assessment
                  <ArrowRight className="w-4 h-4" />
                </Link>
                <Link
                  href="/verify-certificate"
                  className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-6 py-3 rounded-xl bg-[var(--bg-secondary)] border border-[var(--border-color)] text-[var(--text-primary)] hover:border-[#06B6D4] font-semibold text-sm transition-all"
                >
                  <QrCode className="w-4 h-4 text-[#06B6D4]" />
                  Verify Certificate
                </Link>
              </div>

              <div className="flex flex-wrap items-center justify-center lg:justify-start gap-x-4 gap-y-2 pt-1 text-xs text-[var(--text-secondary)]">
                <span className="inline-flex items-center gap-1.5">
                  <CheckCircle2 className="w-3.5 h-3.5 text-[#10B981]" /> 14 IT &amp; Non-IT Domains
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <CheckCircle2 className="w-3.5 h-3.5 text-[#10B981]" /> 152+ Interview Roles
                </span>
                <span className="inline-flex items-center gap-1.5">
                  <CheckCircle2 className="w-3.5 h-3.5 text-[#10B981]" /> 3–12 Mo Internships
                </span>
              </div>
            </div>

            {/* Right Interactive Multi-Career Preview Card */}
            <div className="lg:col-span-7">
              <div className="relative">
                <div className="absolute -inset-2 rounded-3xl bg-gradient-to-tr from-[#7C3AED]/20 via-transparent to-[#06B6D4]/20 blur-2xl pointer-events-none" />

                <div className="relative surface-card rounded-3xl p-4 sm:p-6 shadow-2xl shadow-black/10 dark:shadow-black/40 border border-[var(--border-color)]">
                  {/* Top Bar: Career Role Switcher */}
                  <div className="flex flex-wrap items-center justify-between gap-2 pb-3.5 border-b border-[var(--border-color)]">
                    <span className="text-[11px] font-bold uppercase tracking-wider text-[var(--text-secondary)]">
                      Preview any career:
                    </span>
                    <div className="flex flex-wrap gap-1.5">
                      {roleProfiles.map((role) => {
                        const isActive = role.id === activeRoleId;
                        return (
                          <button
                            key={role.id}
                            type="button"
                            onClick={() => setActiveRoleId(role.id)}
                            className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-lg text-[11px] font-semibold transition-all cursor-pointer border ${
                              isActive
                                ? "bg-[#06B6D4]/15 border-[#06B6D4]/60 text-[#0284C7] dark:text-[#06B6D4]"
                                : "bg-[var(--bg-elevated)] border-transparent text-[var(--text-secondary)] hover:text-[var(--text-primary)]"
                            }`}
                          >
                            <role.icon className="w-3 h-3" />
                            {role.label}
                          </button>
                        );
                      })}
                    </div>
                  </div>

                  {/* Mode Switcher */}
                  <div className="flex flex-wrap items-center justify-between gap-2 pt-3.5 pb-4">
                    <div className="flex items-center gap-2">
                      <span className="w-2 h-2 rounded-full bg-[#10B981]" />
                      <span className="text-xs font-semibold">{currentRole.label} Workspace</span>
                      <span className="text-[11px] text-[var(--text-secondary)] hidden sm:inline">• {currentRole.domain}</span>
                    </div>

                    <div className="inline-flex p-0.5 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)]">
                      {previewTabs.map((tab) => {
                        const active = activeTab === tab.id;
                        return (
                          <button
                            key={tab.id}
                            type="button"
                            onClick={() => setActiveTab(tab.id)}
                            className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-lg text-[11px] font-semibold transition-all cursor-pointer ${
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

                  {/* Dynamic Body */}
                  <div className="min-h-[250px]">
                    <AnimatePresence mode="wait">
                      {activeTab === "assessment" && (
                        <motion.div
                          key={`assess-${currentRole.id}`}
                          initial={{ opacity: 0, y: 6 }}
                          animate={{ opacity: 1, y: 0 }}
                          exit={{ opacity: 0, y: -4 }}
                          transition={{ duration: 0.18 }}
                          className="space-y-3.5"
                        >
                          <div className="flex items-center justify-between">
                            <div>
                              <div className="text-[11px] text-[#06B6D4] font-bold uppercase tracking-wider">
                                Career Readiness Report
                              </div>
                              <div className="text-lg font-bold">{currentRole.label} Diagnostic</div>
                            </div>
                            <div className="text-right">
                              <div className="text-2xl font-extrabold text-[#10B981]">{currentRole.score}%</div>
                              <div className="text-[10px] text-[var(--text-secondary)]">Overall Score</div>
                            </div>
                          </div>

                          <div className="space-y-2.5">
                            {currentRole.metrics.map((item) => (
                              <div key={item.name} className="space-y-1">
                                <div className="flex justify-between text-xs font-medium">
                                  <span>{item.name}</span>
                                  <span className="text-[var(--text-secondary)]">{item.pct}%</span>
                                </div>
                                <div className="h-2 rounded-full bg-[var(--bg-elevated)] overflow-hidden">
                                  <motion.div
                                    initial={{ width: 0 }}
                                    animate={{ width: `${item.pct}%` }}
                                    transition={{ duration: 0.45, ease: "easeOut" }}
                                    className={`h-full rounded-full ${item.color}`}
                                  />
                                </div>
                              </div>
                            ))}
                          </div>

                          <div className="p-3 rounded-xl bg-[#7C3AED]/10 border border-[#7C3AED]/20 text-xs flex items-start gap-2">
                            <Sparkles className="w-4 h-4 text-[#7C3AED] shrink-0 mt-0.5" />
                            <span>
                              <strong>AI Next Step:</strong> {currentRole.aiTip}
                            </span>
                          </div>
                        </motion.div>
                      )}

                      {activeTab === "interview" && (
                        <motion.div
                          key={`int-${currentRole.id}`}
                          initial={{ opacity: 0, y: 6 }}
                          animate={{ opacity: 1, y: 0 }}
                          exit={{ opacity: 0, y: -4 }}
                          transition={{ duration: 0.18 }}
                          className="space-y-3.5"
                        >
                          <div className="flex items-center justify-between">
                            <div className="flex items-center gap-2">
                              <span className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full bg-rose-500/15 text-rose-500 text-[11px] font-semibold">
                                <span className="w-1.5 h-1.5 rounded-full bg-rose-500 animate-pulse" />
                                Live AI Video Interview
                              </span>
                              <span className="text-xs text-[var(--text-secondary)]">{currentRole.interviewRole}</span>
                            </div>
                          </div>

                          <div className="p-4 rounded-2xl bg-[var(--bg-elevated)] border border-[var(--border-color)] space-y-1.5">
                            <div className="text-[10px] font-bold tracking-wider uppercase text-[#7C3AED]">AI Interviewer</div>
                            <p className="text-sm font-medium leading-relaxed">{currentRole.interviewQ}</p>
                          </div>

                          <div className="p-4 rounded-2xl bg-[#10B981]/10 border border-[#10B981]/25 space-y-1.5">
                            <div className="flex items-center justify-between">
                              <span className="text-[10px] font-bold tracking-wider uppercase text-[#10B981]">Instant AI Evaluation</span>
                              <span className="text-xs font-extrabold text-[#10B981]">{currentRole.interviewScore}</span>
                            </div>
                            <p className="text-xs text-[var(--text-secondary)] leading-relaxed">{currentRole.interviewFeedback}</p>
                          </div>
                        </motion.div>
                      )}

                      {activeTab === "certificate" && (
                        <motion.div
                          key={`cert-${currentRole.id}`}
                          initial={{ opacity: 0, y: 6 }}
                          animate={{ opacity: 1, y: 0 }}
                          exit={{ opacity: 0, y: -4 }}
                          transition={{ duration: 0.18 }}
                          className="space-y-3"
                        >
                          <div className="rounded-2xl border border-[#7C3AED]/30 bg-gradient-to-br from-[#0F172A] to-[#1E293B] text-white p-5 space-y-4">
                            <div className="flex items-center justify-between">
                              <div className="flex items-center gap-2">
                                <Award className="w-5 h-5 text-[#F59E0B]" />
                                <span className="text-[11px] font-bold tracking-wider uppercase text-[#F59E0B]">
                                  Internship Completion Proof
                                </span>
                              </div>
                              <span className="text-[10px] font-mono px-2 py-0.5 rounded-full bg-white/10 text-cyan-300">
                                {currentRole.certCode}
                              </span>
                            </div>

                            <div>
                              <div className="text-[11px] text-slate-400">Unlocked after 100% milestone completion</div>
                              <div className="text-lg font-bold mt-0.5">{currentRole.certTitle}</div>
                              <div className="text-xs text-slate-300 mt-1">Duration: {currentRole.certDuration} • Capstone Verified</div>
                            </div>

                            <div className="flex items-center justify-between pt-3 border-t border-white/10">
                              <div className="flex items-center gap-2.5">
                                <div className="w-9 h-9 rounded-lg bg-white text-slate-900 flex items-center justify-center">
                                  <QrCode className="w-5 h-5" />
                                </div>
                                <div>
                                  <div className="text-[10px] text-slate-400 uppercase tracking-wide">Scan to Verify</div>
                                  <div className="text-xs font-semibold text-cyan-300">Live Public Verification</div>
                                </div>
                              </div>
                              <div className="text-right">
                                <div className="text-xs font-semibold">Himanshu Kumar Singh</div>
                                <div className="text-[10px] text-slate-400">CEO and Founder, QYNTRA AI</div>
                              </div>
                            </div>
                          </div>

                          <div className="flex items-center justify-between text-xs px-1">
                            <span className="text-[var(--text-secondary)]">No fake certificates — strict 4-milestone gate</span>
                            <Link href="/verify-certificate" className="font-semibold text-[#06B6D4] hover:underline">
                              Check Live →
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

        {/* 2. DIVERSE CAREERS STRIP */}
        <section className="bg-[var(--bg-secondary)] border-b border-[var(--border-color)] py-5 overflow-hidden">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 flex flex-col sm:flex-row items-center gap-3">
            <span className="text-[11px] font-bold uppercase tracking-wider text-[var(--text-secondary)] shrink-0">
              Built for every field:
            </span>
            <div className="flex flex-wrap justify-center sm:justify-start gap-2">
              {careerStrip.map((role) => (
                <span
                  key={role}
                  className="px-2.5 py-1 rounded-full text-xs font-medium bg-[var(--bg-elevated)] border border-[var(--border-color)] text-[var(--text-secondary)]"
                >
                  {role}
                </span>
              ))}
            </div>
          </div>
        </section>

        {/* 3. PLATFORM IMPACT STATS */}
        <section className="py-12 border-b border-[var(--border-color)]">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-2 lg:grid-cols-4 gap-8">
            {[
              { value: "152+", label: "Career Interview Roles", sub: "IT, AI, Business & Non-IT" },
              { value: "14", label: "Skill Domains", sub: "Curated + AI-generated" },
              { value: "3–12 mo", label: "Virtual Internships", sub: "Milestone-locked proof" },
              { value: "QR + PDF", label: "Verified Certificates", sub: "Instant recruiter check" },
            ].map((stat) => (
              <div key={stat.label} className="text-center lg:text-left lg:pl-5 lg:border-l lg:first:border-l-0 border-[var(--border-color)]">
                <div className="text-2xl sm:text-3xl font-extrabold bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] bg-clip-text text-transparent">
                  {stat.value}
                </div>
                <div className="text-sm font-semibold mt-1">{stat.label}</div>
                <div className="text-xs text-[var(--text-secondary)]">{stat.sub}</div>
              </div>
            ))}
          </div>
        </section>

        {/* 4. BENTO GRID CORE CAPABILITIES */}
        <section className="py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="flex flex-col md:flex-row md:items-end justify-between gap-4 mb-12">
            <div className="max-w-2xl">
              <span className="text-xs font-bold uppercase tracking-wider text-[#06B6D4]">Complete Ecosystem</span>
              <h2 className="text-3xl sm:text-4xl font-bold tracking-tight mt-2">
                One Workspace for Students, Freshers &amp; Professionals
              </h2>
            </div>
            <Link href="/features" className="text-sm font-semibold text-[#7C3AED] hover:underline inline-flex items-center gap-1 shrink-0">
              Explore all features <ArrowRight className="w-4 h-4" />
            </Link>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-5">
            <div className="lg:col-span-2 surface-card rounded-3xl p-7 hover:border-[#7C3AED]/40 transition-all flex flex-col justify-between gap-6">
              <div className="space-y-3">
                <div className="w-11 h-11 rounded-xl bg-[#7C3AED]/15 text-[#7C3AED] flex items-center justify-center">
                  <Video className="w-5 h-5" />
                </div>
                <h3 className="text-xl font-bold">Universal AI Video Interview (152+ Roles)</h3>
                <p className="text-sm text-[var(--text-secondary)] max-w-xl leading-relaxed">
                  Prepare for real interviews across Data Analytics, AI, HR, Marketing, Finance, Design, Engineering, and Software — or paste any Job Description. Features live voice input, face presence verification, and instant explanations when an answer misses the mark.
                </p>
              </div>
              <div className="flex flex-wrap gap-2">
                {["Voice & Mic", "Camera Presence Check", "Instant Correction", "Custom JD Mode", "Resume-Based"].map((tag) => (
                  <span key={tag} className="px-3 py-1 rounded-full text-xs font-medium bg-[var(--bg-elevated)] border border-[var(--border-color)]">
                    {tag}
                  </span>
                ))}
              </div>
            </div>

            <div className="surface-card rounded-3xl p-7 hover:border-[#06B6D4]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#06B6D4]/15 text-[#06B6D4] flex items-center justify-center">
                <Brain className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">AI Skill Assessments</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Fresh, non-repeating tests across 14 IT &amp; Non-IT domains with instant scoring, explanations, and topic-wise gap analysis.
              </p>
            </div>

            <div className="surface-card rounded-3xl p-7 hover:border-[#10B981]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#10B981]/15 text-[#10B981] flex items-center justify-center">
                <Code2 className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">Practice &amp; Problem Arena</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Hands-on logic and coding challenges with automated test-case checking across JavaScript, Python, and C# for technical learners.
              </p>
            </div>

            <div className="lg:col-span-2 surface-card rounded-3xl p-7 hover:border-[#F59E0B]/40 transition-all flex flex-col justify-between gap-6">
              <div className="space-y-3">
                <div className="w-11 h-11 rounded-xl bg-[#F59E0B]/15 text-[#F59E0B] flex items-center justify-center">
                  <Briefcase className="w-5 h-5" />
                </div>
                <h3 className="text-xl font-bold">3–12 Month Virtual Internships</h3>
                <p className="text-sm text-[var(--text-secondary)] max-w-xl leading-relaxed">
                  Structured, real-world tracks for Data, AI, Design, Marketing, Business, and Engineering. Your official Internship Completion Certificate stays locked until all 4 milestones — Assessment, Practical Task, AI Interview, and Capstone Project — reach 100%.
                </p>
              </div>
              <div className="grid grid-cols-2 sm:grid-cols-4 gap-2.5">
                {["1. Skill Assessment", "2. Practical Task", "3. AI Interview", "4. Capstone Project"].map((step) => (
                  <div key={step} className="px-3 py-2 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)] text-xs font-medium text-center">
                    {step}
                  </div>
                ))}
              </div>
            </div>

            <div className="surface-card rounded-3xl p-7 hover:border-[#7C3AED]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#7C3AED]/15 text-[#7C3AED] flex items-center justify-center">
                <Compass className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">Personalized Career Roadmaps</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Step-by-step plans built around your career goal, current level, daily study minutes, and weak areas.
              </p>
            </div>

            <div className="surface-card rounded-3xl p-7 hover:border-[#06B6D4]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#06B6D4]/15 text-[#06B6D4] flex items-center justify-center">
                <BarChart3 className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">Honest Progress Analytics</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Real weekly activity, streaks, topic mastery, and AI-generated readiness summaries — zero fake numbers.
              </p>
            </div>

            <div className="surface-card rounded-3xl p-7 hover:border-[#10B981]/40 transition-all space-y-3">
              <div className="w-11 h-11 rounded-xl bg-[#10B981]/15 text-[#10B981] flex items-center justify-center">
                <ShieldCheck className="w-5 h-5" />
              </div>
              <h3 className="text-xl font-bold">QR-Verified Certificates</h3>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
                Download print-ready Course &amp; Internship PDF certificates featuring a unique ID, signature, and scannable QR code.
              </p>
            </div>
          </div>
        </section>

        {/* 5. INTERACTIVE 14-CATEGORY SKILLS EXPLORER */}
        <section className="py-20 bg-[var(--bg-secondary)] border-y border-[var(--border-color)]">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="text-center max-w-2xl mx-auto mb-10">
              <span className="text-xs font-bold uppercase tracking-wider text-[#7C3AED]">14 Career Domains</span>
              <h2 className="text-3xl sm:text-4xl font-bold tracking-tight mt-2">
                Explore Skills Beyond Just Coding
              </h2>
              <p className="text-sm sm:text-base text-[var(--text-secondary)] mt-3">
                Pick a career domain to see the skills available across assessments, mock interviews, and courses.
              </p>
            </div>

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

        {/* 6. HOW IT WORKS */}
        <section className="py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="text-center max-w-2xl mx-auto mb-14">
            <span className="text-xs font-bold uppercase tracking-wider text-[#06B6D4]">Simple 4-Step Journey</span>
            <h2 className="text-3xl sm:text-4xl font-bold tracking-tight mt-2">How QYNTRA AI Works</h2>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
            {[
              { step: "01", icon: Layout, title: "Choose Your Career", desc: "Select from 14 IT & Non-IT domains and 152+ job roles that match your ambition." },
              { step: "02", icon: Brain, title: "Assess & Practice", desc: "Take fresh AI tests, sharpen practical skills, and face live voice-enabled mock interviews." },
              { step: "03", icon: TrendingUp, title: "Close Weak Areas", desc: "Follow your personalized roadmap and track genuine progress week by week." },
              { step: "04", icon: Award, title: "Prove With QR Proof", desc: "Earn downloadable PDF certificates for courses and completed virtual internships." },
            ].map((item) => (
              <div key={item.step} className="surface-card rounded-3xl p-6">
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

        {/* 7. DIVERSE LEARNER STORIES */}
        <section className="py-20 bg-[var(--bg-secondary)] border-y border-[var(--border-color)]">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="text-center max-w-2xl mx-auto mb-12">
              <span className="text-xs font-bold uppercase tracking-wider text-[#10B981]">Across Every Career</span>
              <h2 className="text-3xl sm:text-4xl font-bold tracking-tight mt-2">
                Loved by Students, Analysts, Marketers &amp; Engineers
              </h2>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
              {[
                {
                  initials: "PD",
                  color: "from-[#06B6D4] to-[#0284C7]",
                  name: "Priya Deshmukh",
                  role: "Data Analytics Intern",
                  quote: "I practiced SQL, Power BI, and executive storytelling here. The milestone-locked internship certificate gave recruiters real confidence in my work.",
                },
                {
                  initials: "RS",
                  color: "from-[#F59E0B] to-[#EA580C]",
                  name: "Rohan Sharma",
                  role: "HR & Talent Executive",
                  quote: "Finally an AI platform that isn't just for coders! The behavioral HR interviews and instant feedback helped me ace my placement rounds.",
                },
                {
                  initials: "AV",
                  color: "from-[#7C3AED] to-[#6366F1]",
                  name: "Ananya Verma",
                  role: "Full Stack Developer",
                  quote: "My baseline assessment spotted weak areas in minutes, and the AI roadmap turned them into strengths with real measurable progress.",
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

        {/* 8. FAQ ACCORDION */}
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

        {/* 9. FINAL CTA BANNER */}
        <section className="pb-20 px-4 sm:px-6 lg:px-8">
          <div className="max-w-7xl mx-auto rounded-3xl bg-gradient-to-r from-[#0F172A] via-[#1E1B4B] to-[#083344] text-white p-8 sm:p-14 text-center relative overflow-hidden border border-white/10">
            <div className="absolute inset-0 pointer-events-none bg-[radial-gradient(circle_at_top_right,_rgba(6,182,212,0.28),transparent_50%),radial-gradient(circle_at_bottom_left,_rgba(124,58,237,0.35),transparent_55%)]" />
            <div className="relative max-w-2xl mx-auto space-y-5">
              <div className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-white/10 border border-white/15 text-xs font-semibold text-cyan-300">
                <Lock className="w-3.5 h-3.5" /> Free to Start • Every Career Welcome
              </div>
              <h2 className="text-3xl sm:text-4xl font-bold tracking-tight">
                Your Career, Benchmarked &amp; Proven with AI
              </h2>
              <p className="text-sm sm:text-base text-slate-300 leading-relaxed">
                Start your first skill assessment, live mock interview, or 3–12 month virtual internship in minutes.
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
                  href="/features"
                  className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-7 py-3.5 rounded-xl bg-white/10 hover:bg-white/15 border border-white/20 text-white font-semibold text-sm transition-colors"
                >
                  Explore Platform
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
