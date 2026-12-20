import Link from "next/link";
import { QyntraLogo } from "@/components/QyntraLogo";

export function Footer() {
  return (
    <footer className="border-t border-[var(--border-color)] bg-[var(--bg-secondary)] mt-auto">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-12 grid grid-cols-1 md:grid-cols-4 gap-8">
        <div className="space-y-3">
          <QyntraLogo size="md" showTagline />
          <p className="text-sm text-[var(--text-secondary)] leading-relaxed">
            AI-powered skill assessment, mock interviews, virtual internships, and verified certificates for every career path.
          </p>
        </div>

        <div>
          <h4 className="font-semibold text-sm mb-3">Platform</h4>
          <ul className="space-y-2 text-sm text-[var(--text-secondary)]">
            <li><Link href="/features" className="hover:text-[#06B6D4]">Features</Link></li>
            <li><Link href="/how-it-works" className="hover:text-[#06B6D4]">How It Works</Link></li>
            <li><Link href="/learning-paths" className="hover:text-[#06B6D4]">Learning Paths</Link></li>
          </ul>
        </div>

        <div>
          <h4 className="font-semibold text-sm mb-3">Company & Trust</h4>
          <ul className="space-y-2 text-sm text-[var(--text-secondary)]">
            <li><Link href="/about" className="hover:text-[#06B6D4]">About Us</Link></li>
            <li><Link href="/contact" className="hover:text-[#06B6D4]">Contact Us</Link></li>
            <li><Link href="/verify-certificate" className="hover:text-[#06B6D4]">Verify Certificate</Link></li>
          </ul>
        </div>

        <div>
          <h4 className="font-semibold text-sm mb-3">Legal</h4>
          <ul className="space-y-2 text-sm text-[var(--text-secondary)]">
            <li><Link href="/privacy" className="hover:text-[#06B6D4]">Privacy Policy</Link></li>
            <li><Link href="/terms" className="hover:text-[#06B6D4]">Terms & Conditions</Link></li>
            <li><Link href="/login" className="hover:text-[#06B6D4]">Sign In</Link></li>
          </ul>
        </div>
      </div>

      <div className="border-t border-[var(--border-color)]">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-5 flex flex-col sm:flex-row items-center justify-between gap-2 text-xs text-[var(--text-secondary)]">
          <span>© 2026 QYNTRA AI. All rights reserved.</span>
          <span>
            Founded by <span className="text-[var(--text-primary)] font-semibold">Himanshu Kumar Singh</span>
          </span>
        </div>
      </div>
    </footer>
  );
}
