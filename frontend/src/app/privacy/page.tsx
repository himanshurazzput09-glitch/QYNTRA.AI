import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";

export default function PrivacyPage() {
  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-3xl mx-auto px-4 py-16 space-y-6">
        <h1 className="text-3xl font-bold">Privacy Policy</h1>
        <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
          QYNTRA AI collects only the account, assessment, coding submission, and learning progress data required to deliver personalized diagnostics and verified certificates. Passwords are hashed using ASP.NET Core Identity, and API keys are never exposed to the browser.
        </p>
      </main>
      <Footer />
    </div>
  );
}
