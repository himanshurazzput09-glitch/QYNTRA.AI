import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { Mail, MapPin, ShieldCheck, Target, Users } from "lucide-react";

export default function AboutPage() {
  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-16 space-y-12">
        <div className="space-y-4">
          <h1 className="text-4xl font-bold tracking-tight">About QYNTRA AI</h1>
          <p className="text-lg text-[var(--text-secondary)] leading-relaxed">
            QYNTRA AI was architected to bridge the gap between theoretical learning and real-world career readiness across 14 IT &amp; Non-IT domains.
          </p>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          {[
            { icon: Target, title: "Our Mission", desc: "Empower students, freshers, and professionals with objective skill diagnostics, live AI mentoring, and actionable roadmaps." },
            { icon: ShieldCheck, title: "Verified Mastery", desc: "Every certificate is backed by real assessment scores or 100% milestone completion—never awarded without merit." },
            { icon: Users, title: "Built for Every Learner", desc: "Designed for students, job seekers, instructors, and academic or bootcamp teams." },
          ].map((item) => (
            <div key={item.title} className="surface-card rounded-2xl p-6 space-y-3">
              <item.icon className="w-6 h-6 text-[#06B6D4]" />
              <h2 className="font-semibold text-lg">{item.title}</h2>
              <p className="text-sm text-[var(--text-secondary)] leading-relaxed">{item.desc}</p>
            </div>
          ))}
        </div>

        <div className="surface-card rounded-2xl p-6 sm:p-8 flex flex-col sm:flex-row sm:items-center justify-between gap-6">
          <div className="space-y-2">
            <div className="inline-flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-[#06B6D4]">
              <MapPin className="w-4 h-4" /> Company Address
            </div>
            <h2 className="font-semibold text-lg">QYNTRA AI Head Office</h2>
            <p className="text-sm text-[var(--text-secondary)] leading-relaxed max-w-xl">
              1/11, Surya Vihar, Dundahera Village, Sector 21, Gurugram, Haryana 122016
            </p>
          </div>
          <a
            href="mailto:qyntraa@gmail.com"
            className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)] text-sm font-medium hover:border-[#06B6D4] transition-colors shrink-0"
          >
            <Mail className="w-4 h-4 text-[#06B6D4]" />
            qyntraa@gmail.com
          </a>
        </div>
      </main>
      <Footer />
    </div>
  );
}
