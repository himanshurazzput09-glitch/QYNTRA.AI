"use client";

import Link from "next/link";
import { motion } from "framer-motion";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import {
  ArrowRight,
  Brain,
  Code2,
  Compass,
  Award,
  BarChart3,
  MessageSquareCode,
  CheckCircle2,
  Sparkles,
  Layers,
  Database,
  Cpu,
  Layout,
  Server,
} from "lucide-react";

const popularSkills = [
  "C#", "ASP.NET Core", "React.js", "Next.js", "TypeScript", "Python",
  "SQL Server", "Data Structures", "Algorithms", "JavaScript", "PostgreSQL", "Git & GitHub",
];

const categories = [
  { icon: Code2, name: "Programming", desc: "C#, Java, Python, JavaScript, TypeScript, C++" },
  { icon: Layout, name: "Frontend", desc: "HTML, CSS, React.js, Next.js, Angular, Tailwind" },
  { icon: Server, name: "Backend", desc: "ASP.NET Core, ASP.NET MVC, Web API, Node.js" },
  { icon: Database, name: "Database", desc: "SQL Server, MySQL, PostgreSQL, MongoDB" },
  { icon: Cpu, name: "CS Fundamentals", desc: "DSA, OS, Computer Networks, DBMS, Git" },
];

const faqs = [
  {
    q: "How does QYNTRA AI evaluate my technical skills?",
    a: "You can take curated or Gemini AI-generated assessments mixing MCQs, True/False, and Short-Answer questions. Every submission is scored by topic and analyzed for knowledge gaps.",
  },
  {
    q: "Is the coding challenge environment safe and real?",
    a: "Yes. Code submissions execute in an isolated sandboxed child process with strict timeouts and test-case verification across JavaScript, Python, and C#.",
  },
  {
    q: "How do I earn a verified certificate?",
    a: "Certificates are only issued when you meet the eligibility threshold—passing an assessment at or above its passing score or completing 100% of a course.",
  },
  {
    q: "Can instructors and admins manage content?",
    a: "Yes. Role-based authorization on ASP.NET Core protects Instructor course authoring and the Admin management console.",
  },
];

export default function HomePage() {
  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />

      <main className="flex-1">
        {/* 1. Hero Section */}
        <section className="relative overflow-hidden py-20 sm:py-28">
          <div className="absolute inset-0 pointer-events-none bg-[radial-gradient(ellipse_at_top,_rgba(124,58,237,0.18),transparent_60%),radial-gradient(ellipse_at_bottom_right,_rgba(6,182,212,0.12),transparent_55%)]" />
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 relative text-center">
            <motion.div
              initial={{ opacity: 0, y: 18 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.45 }}
              className="inline-flex items-center gap-2 px-3.5 py-1.5 rounded-full border border-[#7C3AED]/30 bg-[#7C3AED]/10 text-xs font-medium text-[#06B6D4] mb-6"
            >
              <Sparkles className="w-3.5 h-3.5 text-[#7C3AED]" />
              Powered by Google Gemini AI & ASP.NET Core 10
            </motion.div>

            <motion.h1
              initial={{ opacity: 0, y: 18 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.5, delay: 0.05 }}
              className="text-4xl sm:text-5xl lg:text-6xl font-bold tracking-tight max-w-4xl mx-auto leading-[1.1]"
            >
              Unlock Your Potential with{" "}
              <span className="bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] bg-clip-text text-transparent">
                AI-Powered Learning
              </span>
            </motion.h1>

            <motion.p
              initial={{ opacity: 0, y: 16 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.5, delay: 0.12 }}
              className="mt-6 text-lg text-[var(--text-secondary)] max-w-2xl mx-auto leading-relaxed"
            >
              Assess your skills, discover your strengths, improve your weaknesses, and build your future with personalized AI learning.
            </motion.p>

            <motion.div
              initial={{ opacity: 0, y: 16 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ duration: 0.5, delay: 0.18 }}
              className="mt-9 flex flex-col sm:flex-row items-center justify-center gap-4"
            >
              <Link
                href="/register"
                className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-6 py-3.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] text-white font-semibold text-sm shadow-lg shadow-[#7C3AED]/25 transition-all"
              >
                Start Free Assessment
                <ArrowRight className="w-4 h-4" />
              </Link>
              <Link
                href="/features"
                className="w-full sm:w-auto inline-flex items-center justify-center gap-2 px-6 py-3.5 rounded-xl surface-card hover:border-[#06B6D4]/50 font-semibold text-sm transition-all"
              >
                Explore Features
              </Link>
            </motion.div>
          </div>
        </section>

        {/* 2. Platform Statistics */}
        <section className="border-y border-[var(--border-color)] bg-[var(--bg-secondary)] py-10">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 grid grid-cols-2 md:grid-cols-4 gap-8 text-center">
            {[
              { value: "28+", label: "Technical Skills" },
              { value: "5", label: "Core Career Categories" },
              { value: "AI-First", label: "Gemini Evaluation Engine" },
              { value: "PDF", label: "Verified Certificates" },
            ].map((stat) => (
              <div key={stat.label}>
                <div className="text-2xl sm:text-3xl font-bold text-[#06B6D4]">{stat.value}</div>
                <div className="text-xs sm:text-sm text-[var(--text-secondary)] mt-1">{stat.label}</div>
              </div>
            ))}
          </div>
        </section>

        {/* 3. Product Introduction & Main Features */}
        <section className="py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="text-center max-w-2xl mx-auto mb-14">
            <h2 className="text-3xl font-bold tracking-tight">Everything You Need to Master Engineering</h2>
            <p className="mt-3 text-[var(--text-secondary)]">
              QYNTRA AI combines diagnostic assessments, sandboxed coding challenges, mock interviews, and adaptive roadmaps in one unified workspace.
            </p>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
            {[
              { icon: Brain, title: "AI Skill Assessments", desc: "Dynamic MCQ, True/False, and AI-graded short-answer tests with topic-level gap detection." },
              { icon: Code2, title: "Coding Challenge Arena", desc: "Solve algorithmic problems in JavaScript, Python, and C# with isolated test-case execution." },
              { icon: MessageSquareCode, title: "AI Interview Simulator", desc: "Practice technical and HR interviews with instant scoring on accuracy and communication." },
              { icon: Compass, title: "Personalized Roadmaps", desc: "Generate week-by-week learning plans tailored to your career goal, schedule, and weak topics." },
              { icon: BarChart3, title: "Performance Analytics", desc: "Track skill growth, weekly learning hours, streaks, and AI performance reports." },
              { icon: Award, title: "Verified Certificates", desc: "Earn downloadable PDF certificates with unique verification codes upon passing milestones." },
            ].map((f) => (
              <div key={f.title} className="surface-card rounded-2xl p-6 hover:border-[#7C3AED]/40 transition-colors">
                <div className="w-11 h-11 rounded-xl bg-[#7C3AED]/15 text-[#7C3AED] flex items-center justify-center mb-4">
                  <f.icon className="w-5 h-5" />
                </div>
                <h3 className="font-semibold text-lg mb-2">{f.title}</h3>
                <p className="text-sm text-[var(--text-secondary)] leading-relaxed">{f.desc}</p>
              </div>
            ))}
          </div>
        </section>

        {/* 4. How QYNTRA AI Works */}
        <section className="py-20 bg-[var(--bg-secondary)] border-y border-[var(--border-color)]">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="text-center max-w-2xl mx-auto mb-14">
              <h2 className="text-3xl font-bold tracking-tight">How QYNTRA AI Works</h2>
              <p className="mt-3 text-[var(--text-secondary)]">A structured 4-step loop from baseline diagnosis to job readiness.</p>
            </div>
            <div className="grid grid-cols-1 md:grid-cols-4 gap-6">
              {[
                { step: "01", title: "Choose Your Skill", desc: "Pick from 28+ programming, frontend, backend, database, and CS skills." },
                { step: "02", title: "Take AI Assessment", desc: "Complete timed tests with auto-save, review flags, and instant explanations." },
                { step: "03", title: "Follow Your Roadmap", desc: "Get an AI-generated roadmap targeting your exact knowledge gaps." },
                { step: "04", title: "Prove & Certify", desc: "Pass coding challenges, ace mock interviews, and download verified PDFs." },
              ].map((s) => (
                <div key={s.step} className="surface-card rounded-2xl p-6">
                  <span className="text-xs font-mono font-bold text-[#06B6D4]">STEP {s.step}</span>
                  <h3 className="font-semibold text-base mt-2 mb-2">{s.title}</h3>
                  <p className="text-sm text-[var(--text-secondary)]">{s.desc}</p>
                </div>
              ))}
            </div>
          </div>
        </section>

        {/* 5. Popular Skills & Learning Categories */}
        <section className="py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="grid grid-cols-1 lg:grid-cols-2 gap-12 items-start">
            <div>
              <h2 className="text-2xl font-bold tracking-tight mb-4">Popular Technical Skills</h2>
              <p className="text-sm text-[var(--text-secondary)] mb-6">
                Benchmark your readiness across high-demand industry technologies.
              </p>
              <div className="flex flex-wrap gap-2.5">
                {popularSkills.map((skill) => (
                  <span
                    key={skill}
                    className="px-3.5 py-2 rounded-xl surface-card text-sm font-medium hover:border-[#06B6D4]/50 transition-colors"
                  >
                    {skill}
                  </span>
                ))}
              </div>
            </div>

            <div className="space-y-3">
              <h2 className="text-2xl font-bold tracking-tight mb-4">Learning Categories</h2>
              {categories.map((c) => (
                <div key={c.name} className="surface-card rounded-xl p-4 flex items-center gap-4">
                  <div className="w-10 h-10 rounded-lg bg-[#06B6D4]/15 text-[#06B6D4] flex items-center justify-center shrink-0">
                    <c.icon className="w-5 h-5" />
                  </div>
                  <div>
                    <h3 className="font-semibold text-sm">{c.name}</h3>
                    <p className="text-xs text-[var(--text-secondary)]">{c.desc}</p>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </section>

        {/* 6. Testimonials */}
        <section className="py-20 bg-[var(--bg-secondary)] border-y border-[var(--border-color)]">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <h2 className="text-3xl font-bold tracking-tight text-center mb-12">Trusted by Learners & Engineers</h2>
            <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
              {[
                { name: "Ananya Verma", role: "CS Graduate → .NET Developer", quote: "The AI assessment pinpointed my gaps in EF Core tracking and async/await within 15 minutes. My roadmap got me interview-ready." },
                { name: "Karthik Nair", role: "Frontend Engineer", quote: "Practicing React hooks alongside the AI Interview Simulator helped me structure clear, concise architectural answers." },
                { name: "Priya Deshmukh", role: "Technical Bootcamp Instructor", quote: "Having real course modules, coding test cases, and role-based analytics in one clean platform saves hours every week." },
              ].map((t) => (
                <div key={t.name} className="surface-card rounded-2xl p-6 space-y-4">
                  <p className="text-sm text-[var(--text-secondary)] leading-relaxed">“{t.quote}”</p>
                  <div>
                    <div className="font-semibold text-sm">{t.name}</div>
                    <div className="text-xs text-[#06B6D4]">{t.role}</div>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </section>

        {/* 7. Pricing Preview */}
        <section className="py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="text-center max-w-2xl mx-auto mb-12">
            <h2 className="text-3xl font-bold tracking-tight">Simple, Transparent Plans</h2>
            <p className="mt-2 text-[var(--text-secondary)]">Start free and upgrade when you need unlimited AI simulations.</p>
          </div>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-6 max-w-5xl mx-auto">
            {[
              { name: "Starter", price: "$0", desc: "For students exploring their baseline", items: ["5 AI Skill Assessments / mo", "Coding Arena access", "Basic Learning Roadmap"] },
              { name: "Pro Learner", price: "$19", desc: "For active job seekers & developers", popular: true, items: ["Unlimited AI Assessments", "Unlimited AI Mock Interviews", "Verified PDF Certificates", "Full Performance Analytics"] },
              { name: "Campus & Teams", price: "$49", desc: "For bootcamps & engineering teams", items: ["Instructor Course Builder", "Admin Analytics Console", "Cohort Progress Tracking"] },
            ].map((p) => (
              <div
                key={p.name}
                className={`surface-card rounded-2xl p-6 flex flex-col ${p.popular ? "border-[#7C3AED] ring-1 ring-[#7C3AED]/40" : ""}`}
              >
                <div className="flex items-center justify-between">
                  <h3 className="font-semibold text-lg">{p.name}</h3>
                  {p.popular && <span className="text-xs px-2.5 py-0.5 rounded-full bg-[#7C3AED]/20 text-[#7C3AED] font-medium">Popular</span>}
                </div>
                <div className="mt-4 text-3xl font-bold">{p.price}<span className="text-sm font-normal text-[var(--text-secondary)]">/mo</span></div>
                <p className="text-xs text-[var(--text-secondary)] mt-1 mb-6">{p.desc}</p>
                <ul className="space-y-2.5 text-sm flex-1 mb-6">
                  {p.items.map((it) => (
                    <li key={it} className="flex items-center gap-2">
                      <CheckCircle2 className="w-4 h-4 text-[#10B981] shrink-0" />
                      <span>{it}</span>
                    </li>
                  ))}
                </ul>
                <Link
                  href="/register"
                  className={`text-center py-2.5 rounded-xl text-sm font-semibold transition-colors ${
                    p.popular ? "bg-[#7C3AED] hover:bg-[#6D28D9] text-white" : "border border-[var(--border-color)] hover:bg-[var(--bg-elevated)]"
                  }`}
                >
                  Get Started
                </Link>
              </div>
            ))}
          </div>
        </section>

        {/* 8. FAQ */}
        <section className="py-20 bg-[var(--bg-secondary)] border-t border-[var(--border-color)]">
          <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
            <h2 className="text-3xl font-bold tracking-tight text-center mb-10">Frequently Asked Questions</h2>
            <div className="space-y-4">
              {faqs.map((f) => (
                <div key={f.q} className="surface-card rounded-2xl p-6">
                  <h3 className="font-semibold text-base mb-2">{f.q}</h3>
                  <p className="text-sm text-[var(--text-secondary)] leading-relaxed">{f.a}</p>
                </div>
              ))}
            </div>
          </div>
        </section>
      </main>

      <Footer />
    </div>
  );
}
