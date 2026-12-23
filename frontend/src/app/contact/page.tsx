"use client";

import React, { useState } from "react";
import { Navbar } from "@/components/Navbar";
import { Footer } from "@/components/Footer";
import { useToast } from "@/context/Providers";

export default function ContactPage() {
  const { showToast } = useToast();
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [message, setMessage] = useState("");

  const onSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    showToast("Message received! Our team will respond within 24 hours.", "success");
    setName("");
    setEmail("");
    setMessage("");
  };

  return (
    <div className="min-h-screen flex flex-col">
      <Navbar />
      <main className="flex-1 max-w-xl mx-auto w-full px-4 py-16">
        <div className="surface-card rounded-2xl p-8 space-y-6">
          <div>
            <h1 className="text-3xl font-bold">Contact Us</h1>
            <p className="text-sm text-[var(--text-secondary)] mt-1">
              Questions about QYNTRA AI? Reach us directly at{" "}
              <a href="mailto:qyntraa@gmail.com" className="text-[#06B6D4] font-medium hover:underline">
                qyntraa@gmail.com
              </a>{" "}
              or send us a note below.
            </p>
            <p className="text-xs text-[var(--text-secondary)] mt-2">
              Office: 1/11, Surya Vihar, Dundahera Village, Sector 21, Gurugram, Haryana 122016
            </p>
          </div>
          <form onSubmit={onSubmit} className="space-y-4">
            <div>
              <label className="block text-xs font-medium mb-1">Name</label>
              <input required value={name} onChange={(e) => setName(e.target.value)} className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            </div>
            <div>
              <label className="block text-xs font-medium mb-1">Email</label>
              <input required type="email" value={email} onChange={(e) => setEmail(e.target.value)} className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            </div>
            <div>
              <label className="block text-xs font-medium mb-1">Message</label>
              <textarea required rows={4} value={message} onChange={(e) => setMessage(e.target.value)} className="w-full px-3 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            </div>
            <button type="submit" className="w-full py-2.5 rounded-xl bg-[#7C3AED] text-white font-semibold text-sm hover:bg-[#6D28D9]">
              Send Message
            </button>
          </form>
        </div>
      </main>
      <Footer />
    </div>
  );
}
