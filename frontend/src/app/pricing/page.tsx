import Link from "next/link";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { CheckCircle2 } from "lucide-react";

export default function PricingPage() {
  const plans = [
    { name: "Starter", price: "$0", desc: "Explore AI diagnostics & coding", features: ["5 AI Skill Assessments / month", "Coding Arena (JS, Python, C#)", "1 Personalized Roadmap", "Community Courses"] },
    { name: "Pro Learner", price: "$19", popular: true, desc: "Full power for job seekers", features: ["Unlimited AI Assessments", "Unlimited AI Mock Interviews", "Unlimited Roadmaps", "Verified PDF Certificates", "AI Performance Reports"] },
    { name: "Teams & Campus", price: "$49", desc: "For bootcamps & universities", features: ["Everything in Pro", "Instructor Course Authoring", "Admin Analytics & Audit Logs", "Role & User Management"] },
  ];

  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-16 space-y-10">
        <div className="text-center space-y-3">
          <h1 className="text-4xl font-bold tracking-tight">Pricing Plans</h1>
          <p className="text-[var(--text-secondary)]">Transparent plans built for students, developers, and organizations.</p>
        </div>
        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          {plans.map((p) => (
            <div key={p.name} className={`surface-card rounded-2xl p-6 flex flex-col ${p.popular ? "border-[#7C3AED]" : ""}`}>
              <h2 className="font-semibold text-lg">{p.name}</h2>
              <div className="text-3xl font-bold mt-3">{p.price}<span className="text-sm font-normal text-[var(--text-secondary)]">/mo</span></div>
              <p className="text-xs text-[var(--text-secondary)] mt-1 mb-6">{p.desc}</p>
              <ul className="space-y-2.5 text-sm flex-1 mb-6">
                {p.features.map((f) => (
                  <li key={f} className="flex items-center gap-2"><CheckCircle2 className="w-4 h-4 text-[#10B981]" />{f}</li>
                ))}
              </ul>
              <Link href="/register" className="text-center py-2.5 rounded-xl bg-[#7C3AED] text-white text-sm font-semibold hover:bg-[#6D28D9]">
                Choose {p.name}
              </Link>
            </div>
          ))}
        </div>
      </main>
      <Footer />
    </div>
  );
}
