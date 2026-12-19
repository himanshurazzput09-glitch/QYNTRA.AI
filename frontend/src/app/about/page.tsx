import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { ShieldCheck, Target, Users } from "lucide-react";

export default function AboutPage() {
  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-16 space-y-12">
        <div className="space-y-4">
          <h1 className="text-4xl font-bold tracking-tight">About QYNTRA AI</h1>
          <p className="text-lg text-[var(--text-secondary)] leading-relaxed">
            QYNTRA AI was architected to bridge the gap between theoretical coursework and production software engineering readiness.
          </p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          {[
            { icon: Target, title: "Our Mission", desc: "Empower students, freshers, and developers with objective skill diagnostics and actionable AI-guided roadmaps." },
            { icon: ShieldCheck, title: "Verified Mastery", desc: "Every certificate is backed by real assessment scores or 100% course completion—never awarded without merit." },
            { icon: Users, title: "Built for Teams & Learners", desc: "Designed for individual learners, technical instructors, and academic or bootcamp administrators." },
          ].map((item) => (
            <div key={item.title} className="surface-card rounded-2xl p-6 space-y-3">
              <item.icon className="w-6 h-6 text-[#06B6D4]" />
              <h2 className="font-semibold text-lg">{item.title}</h2>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">{item.desc}</p>
            </div>
          ))}
        </div>
      </main>
      <Footer />
    </div>
  );
}
