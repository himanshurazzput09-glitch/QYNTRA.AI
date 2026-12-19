"use client";

import React, { useState } from "react";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { apiFetch } from "@/lib/api";
import { Award, CheckCircle2, Search } from "lucide-react";

interface VerifiedCert {
  certificateNumber: string;
  studentName: string;
  title: string;
  issuedAt: string;
  score: number;
  verificationCode: string;
  isValid: boolean;
}

export default function VerifyCertificatePage() {
  const [code, setCode] = useState("");
  const [cert, setCert] = useState<VerifiedCert | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);

  const handleVerify = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError("");
    setCert(null);
    try {
      const res = await apiFetch<VerifiedCert>(`/api/certificates/verify/${encodeURIComponent(code.trim())}`);
      setCert(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Certificate not found");
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-xl mx-auto w-full px-4 py-16 space-y-6">
        <div className="surface-card rounded-2xl p-8 space-y-5">
          <div className="flex items-center gap-3">
            <Award className="w-7 h-7 text-[#06B6D4]" />
            <div>
              <h1 className="text-2xl font-bold">Verify Certificate</h1>
              <p className="text-xs text-[var(--text-secondary)]">Enter a QYNTRA AI Certificate ID or Verification Code.</p>
            </div>
          </div>

          <form onSubmit={handleVerify} className="flex gap-2">
            <input
              required
              value={code}
              onChange={(e) => setCode(e.target.value)}
              placeholder="e.g. VER-ABC1234567 or QYN-202612-..."
              className="flex-1 px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
            />
            <button
              type="submit"
              disabled={loading}
              className="px-4 py-2.5 rounded-xl bg-[#7C3AED] text-white text-sm font-semibold inline-flex items-center gap-1.5"
            >
              <Search className="w-4 h-4" />
              {loading ? "Checking..." : "Verify"}
            </button>
          </form>

          {error && <p className="text-sm text-red-400">{error}</p>}

          {cert && (
            <div className="rounded-xl border border-[#10B981]/40 bg-[#10B981]/10 p-5 space-y-2">
              <div className="flex items-center gap-2 text-[#10B981] font-semibold text-sm">
                <CheckCircle2 className="w-5 h-5" />
                {cert.isValid ? "Valid QYNTRA AI Certificate" : "Revoked Certificate"}
              </div>
              <div className="text-lg font-bold">{cert.studentName}</div>
              <div className="text-sm text-[#06B6D4]">{cert.title}</div>
              <div className="text-xs text-[var(--text-secondary)] pt-1">
                Certificate ID: {cert.certificateNumber} • Score: {cert.score.toFixed(1)}% • Issued:{" "}
                {new Date(cert.issuedAt).toLocaleDateString()}
              </div>
            </div>
          )}
        </div>
      </main>
      <Footer />
    </div>
  );
}
