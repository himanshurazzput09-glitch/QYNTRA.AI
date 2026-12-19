import Link from "next/link";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";

const paths = [
  { title: "ASP.NET Full Stack Developer", weeks: "8–12 Weeks", skills: ["C#", "ASP.NET Core", "SQL Server", "React.js", "Next.js"] },
  { title: "Frontend Developer", weeks: "6–8 Weeks", skills: ["HTML", "CSS", "JavaScript", "TypeScript", "Tailwind CSS"] },
  { title: "Backend Developer", weeks: "8–10 Weeks", skills: ["C#", "ASP.NET Core", "Web API", "PostgreSQL", "REST API"] },
  { title: "React Developer", weeks: "6 Weeks", skills: ["JavaScript", "TypeScript", "React.js", "Next.js", "Git & GitHub"] },
  { title: "Data Analyst", weeks: "8 Weeks", skills: ["Python", "SQL Server", "PostgreSQL", "DBMS", "Data Structures"] },
  { title: "Python Developer", weeks: "8 Weeks", skills: ["Python", "Algorithms", "REST API", "PostgreSQL", "Git & GitHub"] },
  { title: "Java Developer", weeks: "10 Weeks", skills: ["Java", "Data Structures", "Algorithms", "MySQL", "REST API"] },
];

export default function LearningPathsPage() {
  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 py-16 space-y-10">
        <div className="text-center max-w-2xl mx-auto space-y-3">
          <h1 className="text-4xl font-bold tracking-tight">Career Learning Paths</h1>
          <p className="text-[var(--text-secondary)]">Pick a career track and let QYNTRA AI adapt every module to your assessment results.</p>
        </div>
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          {paths.map((p) => (
            <div key={p.title} className="surface-card rounded-2xl p-6 flex flex-col justify-between space-y-4">
              <div>
                <span className="text-xs font-medium text-[#06B6D4]">{p.weeks}</span>
                <h2 className="font-semibold text-lg mt-1">{p.title}</h2>
                <div className="flex flex-wrap gap-1.5 mt-4">
                  {p.skills.map((s) => (
                    <span key={s} className="px-2.5 py-1 rounded-lg bg-[var(--bg-elevated)] text-xs">{s}</span>
                  ))}
                </div>
              </div>
              <Link href="/register" className="text-sm font-medium text-[#7C3AED] hover:underline">
                Generate this roadmap →
              </Link>
            </div>
          ))}
        </div>
      </main>
      <Footer />
    </div>
  );
}
