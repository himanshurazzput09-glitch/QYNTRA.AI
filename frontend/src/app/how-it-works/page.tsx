import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";

export default function HowItWorksPage() {
  const steps = [
    { num: "01", title: "Create Your Profile & Goal", desc: "Register as a Student or Instructor, set your target engineering role, and configure your daily learning budget." },
    { num: "02", title: "Diagnose with AI Assessments", desc: "Take timed assessments with question navigation, mark-for-review, auto-save, and instant topic-wise scoring." },
    { num: "03", title: "Close Gaps with Roadmaps & Courses", desc: "Follow your Gemini-generated roadmap, complete course modules, and practice in the Coding Arena." },
    { num: "04", title: "Ace Interviews & Get Certified", desc: "Practice in the AI Interview Simulator and download verified PDF certificates." },
  ];

  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-16 space-y-10">
        <div className="text-center space-y-3">
          <h1 className="text-4xl font-bold tracking-tight">How QYNTRA AI Works</h1>
          <p className="text-[var(--text-secondary)]">From skill assessment to job-ready mastery in four structured stages.</p>
        </div>
        <div className="space-y-4">
          {steps.map((s) => (
            <div key={s.num} className="surface-card rounded-2xl p-6 flex items-start gap-5">
              <span className="text-2xl font-mono font-bold text-[#06B6D4]">{s.num}</span>
              <div>
                <h2 className="font-semibold text-lg">{s.title}</h2>
                <p className="text-sm text-[var(--text-secondary)] mt-1">{s.desc}</p>
              </div>
            </div>
          ))}
        </div>
      </main>
      <Footer />
    </div>
  );
}
