import Link from "next/link";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { Award, BarChart3, BookOpen, Brain, Code2, Compass, MessageSquareCode } from "lucide-react";

const featureList = [
  { icon: Brain, title: "AI Skill Assessments", desc: "28+ technical skills across Programming, Frontend, Backend, Databases, and CS Fundamentals with MCQ, True/False, and AI-evaluated short answers." },
  { icon: Code2, title: "Sandboxed Coding Arena", desc: "Write and run JavaScript, Python, and C# solutions against hidden test cases in an isolated execution environment." },
  { icon: MessageSquareCode, title: "AI Interview Preparation", desc: "Simulate technical and HR interviews with instant feedback on technical accuracy, communication clarity, and suggested model answers." },
  { icon: Compass, title: "Adaptive Learning Roadmaps", desc: "Generate structured multi-week roadmaps tailored to your career goal, current skill level, and daily study time." },
  { icon: BookOpen, title: "Structured Courses & Progress", desc: "Enroll in modular courses, track lesson completion, bookmark favorites, and earn completion certificates." },
  { icon: BarChart3, title: "AI Performance Analytics", desc: "Visualize weekly activity, skill comparisons, topic mastery, and generate AI performance reports." },
  { icon: Award, title: "Verifiable PDF Certificates", desc: "Download high-resolution PDF certificates with unique verification codes anyone can validate." },
];

export default function FeaturesPage() {
  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 py-16 space-y-12">
        <div className="text-center max-w-2xl mx-auto space-y-3">
          <h1 className="text-4xl font-bold tracking-tight">Platform Features</h1>
          <p className="text-[var(--text-secondary)]">Every module is backed by ASP.NET Core 10 APIs, SQL Server persistence, and Google Gemini AI.</p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {featureList.map((f) => (
            <div key={f.title} className="surface-card rounded-2xl p-6 space-y-3">
              <div className="w-10 h-10 rounded-xl bg-[#7C3AED]/15 text-[#7C3AED] flex items-center justify-center">
                <f.icon className="w-5 h-5" />
              </div>
              <h2 className="font-semibold text-lg">{f.title}</h2>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">{f.desc}</p>
            </div>
          ))}
        </div>

        <div className="text-center">
          <Link href="/register" className="inline-flex px-6 py-3 rounded-xl bg-[#7C3AED] text-white font-semibold text-sm hover:bg-[#6D28D9]">
            Start Free Assessment
          </Link>
        </div>
      </main>
      <Footer />
    </div>
  );
}
