import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";

export default function TermsPage() {
  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-3xl mx-auto px-4 py-16 space-y-6">
        <h1 className="text-3xl font-bold">Terms & Conditions</h1>
        <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
          By using QYNTRA AI, you agree to submit your own original solutions in assessments and coding challenges. Certificates are issued strictly upon meeting verified passing thresholds and may be revoked if academic dishonesty is detected.
        </p>
      </main>
      <Footer />
    </div>
  );
}
