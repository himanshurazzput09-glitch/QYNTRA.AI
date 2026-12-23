"use client";

import React, { useState } from "react";
import { Check, Copy } from "lucide-react";

function CodeBlock({ language, code }: { language: string; code: string }) {
  const [copied, setCopied] = useState(false);

  const copyCode = async () => {
    try {
      await navigator.clipboard.writeText(code);
      setCopied(true);
      setTimeout(() => setCopied(false), 1800);
    } catch {
      // clipboard unavailable
    }
  };

  return (
    <div className="my-3 rounded-xl overflow-hidden border border-white/10 bg-[#0B1220] text-slate-100">
      <div className="flex items-center justify-between px-3.5 py-2 bg-[#111A2E] border-b border-white/10 text-[11px]">
        <span className="font-mono uppercase tracking-wider text-cyan-300 font-semibold">
          {language || "code"}
        </span>
        <button
          type="button"
          onClick={copyCode}
          className="inline-flex items-center gap-1 px-2 py-0.5 rounded-md hover:bg-white/10 text-slate-300 hover:text-white transition-colors cursor-pointer"
        >
          {copied ? <Check className="w-3.5 h-3.5 text-emerald-400" /> : <Copy className="w-3.5 h-3.5" />}
          {copied ? "Copied" : "Copy"}
        </button>
      </div>
      <pre className="p-3.5 overflow-x-auto text-xs sm:text-[13px] leading-relaxed font-mono">
        <code>{code}</code>
      </pre>
    </div>
  );
}

function renderInline(text: string): React.ReactNode[] {
  const nodes: React.ReactNode[] = [];
  const regex = /(\*\*[^*]+\*\*|`[^`]+`|\*[^*]+\*)/g;
  let lastIndex = 0;
  let match: RegExpExecArray | null;
  let key = 0;

  while ((match = regex.exec(text)) !== null) {
    if (match.index > lastIndex) {
      nodes.push(<span key={key++}>{text.slice(lastIndex, match.index)}</span>);
    }
    const token = match[0];
    if (token.startsWith("**") && token.endsWith("**")) {
      nodes.push(<strong key={key++} className="font-semibold text-[var(--text-primary)]">{token.slice(2, -2)}</strong>);
    } else if (token.startsWith("`") && token.endsWith("`")) {
      nodes.push(
        <code
          key={key++}
          className="px-1.5 py-0.5 rounded-md bg-[#7C3AED]/15 text-[#7C3AED] dark:text-[#22D3EE] font-mono text-[0.88em]"
        >
          {token.slice(1, -1)}
        </code>
      );
    } else if (token.startsWith("*") && token.endsWith("*")) {
      nodes.push(<em key={key++} className="italic">{token.slice(1, -1)}</em>);
    }
    lastIndex = regex.lastIndex;
  }

  if (lastIndex < text.length) {
    nodes.push(<span key={key++}>{text.slice(lastIndex)}</span>);
  }
  return nodes;
}

function renderTextBlock(block: string, blockKey: number) {
  const lines = block.split("\n");
  const elements: React.ReactNode[] = [];
  let i = 0;
  let key = 0;

  while (i < lines.length) {
    const line = lines[i].trimEnd();

    if (!line.trim()) {
      i++;
      continue;
    }

    if (line.startsWith("### ")) {
      elements.push(
        <h4 key={key++} className="font-bold text-sm sm:text-base mt-3 mb-1 text-[var(--text-primary)]">
          {renderInline(line.slice(4))}
        </h4>
      );
      i++;
      continue;
    }
    if (line.startsWith("## ")) {
      elements.push(
        <h3 key={key++} className="font-bold text-base sm:text-lg mt-3 mb-1.5 text-[var(--text-primary)]">
          {renderInline(line.slice(3))}
        </h3>
      );
      i++;
      continue;
    }
    if (line.startsWith("# ")) {
      elements.push(
        <h2 key={key++} className="font-extrabold text-lg mt-3 mb-1.5 text-[var(--text-primary)]">
          {renderInline(line.slice(2))}
        </h2>
      );
      i++;
      continue;
    }

    if (line.startsWith("> ")) {
      elements.push(
        <blockquote
          key={key++}
          className="my-2 pl-3 border-l-2 border-[#06B6D4] text-xs sm:text-sm text-[var(--text-secondary)] italic"
        >
          {renderInline(line.slice(2))}
        </blockquote>
      );
      i++;
      continue;
    }

    if (/^[-*•]\s+/.test(line.trimStart())) {
      const items: string[] = [];
      while (i < lines.length && /^[-*•]\s+/.test(lines[i].trimStart())) {
        items.push(lines[i].trimStart().replace(/^[-*•]\s+/, ""));
        i++;
      }
      elements.push(
        <ul key={key++} className="my-1.5 space-y-1 pl-5 list-disc text-sm leading-relaxed">
          {items.map((it, idx) => (
            <li key={idx}>{renderInline(it)}</li>
          ))}
        </ul>
      );
      continue;
    }

    if (/^\d+\.\s+/.test(line.trimStart())) {
      const items: string[] = [];
      while (i < lines.length && /^\d+\.\s+/.test(lines[i].trimStart())) {
        items.push(lines[i].trimStart().replace(/^\d+\.\s+/, ""));
        i++;
      }
      elements.push(
        <ol key={key++} className="my-1.5 space-y-1 pl-5 list-decimal text-sm leading-relaxed">
          {items.map((it, idx) => (
            <li key={idx}>{renderInline(it)}</li>
          ))}
        </ol>
      );
      continue;
    }

    elements.push(
      <p key={key++} className="my-1.5 text-sm leading-relaxed">
        {renderInline(line)}
      </p>
    );
    i++;
  }

  return <div key={blockKey}>{elements}</div>;
}

export function TutorMarkdown({ content }: { content: string }) {
  const safeContent = typeof content === "string" ? content : String(content ?? "");
  const segments: React.ReactNode[] = [];
  const fenceRegex = /```([a-zA-Z0-9_+#.-]*)\n([\s\S]*?)```/g;
  let lastIndex = 0;
  let match: RegExpExecArray | null;
  let key = 0;

  while ((match = fenceRegex.exec(safeContent)) !== null) {
    if (match.index > lastIndex) {
      segments.push(renderTextBlock(safeContent.slice(lastIndex, match.index), key++));
    }
    segments.push(<CodeBlock key={key++} language={match[1]} code={match[2].replace(/\n$/, "")} />);
    lastIndex = fenceRegex.lastIndex;
  }

  if (lastIndex < safeContent.length) {
    segments.push(renderTextBlock(safeContent.slice(lastIndex), key++));
  }

  return <div className="space-y-0.5 break-words">{segments}</div>;
}
