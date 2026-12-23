"use client";

import React, { useEffect, useRef, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { TutorMarkdown } from "@/components/TutorMarkdown";
import { ConfirmDialog, LoadingSkeleton } from "@/components/UIHelpers";
import { API_BASE, apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import {
  AlertTriangle,
  BarChart3,
  BookOpen,
  Check,
  Code2,
  Copy,
  Edit3,
  FileText,
  GraduationCap,
  ImagePlus,
  Languages,
  Menu,
  MessageSquare,
  Mic,
  MicOff,
  NotebookPen,
  Plus,
  RefreshCw,
  Send,
  Sparkles,
  Target,
  Trash2,
  Volume2,
  VolumeX,
  X,
} from "lucide-react";

type TutorMode = "learn" | "coding" | "practice" | "exam" | "communication" | "notes";
type TutorLang = "hinglish" | "en" | "hi";
type TutorDifficulty = "beginner" | "intermediate" | "advanced";

interface TutorStatus {
  aiConfigured: boolean;
  provider: string;
  model: string;
  dailyUsed: number;
  dailyLimit: number;
  isFreeForAllStudents: boolean;
  configNotice?: string;
}

interface TutorConversation {
  id: string;
  title: string;
  mode: TutorMode;
  language: TutorLang;
  difficulty: TutorDifficulty;
  subject?: string;
  messageCount: number;
  updatedAt: string;
}

interface TutorMessage {
  id: string;
  conversationId: string;
  role: "user" | "assistant";
  content: string;
  mode: string;
  attachmentName?: string;
  attachmentMimeType?: string;
  attachmentSizeBytes?: number;
  hasImage: boolean;
  isError: boolean;
  createdAt: string;
}

interface TutorProgress {
  totalQuestionsAsked: number;
  topicsStudied: number;
  practiceQuestionsCompleted: number;
  practiceCorrect: number;
  practiceIncorrect: number;
  overallPracticeAccuracy: number;
  dailyStreak: number;
  dailyUsed: number;
  dailyLimit: number;
  recentlyStudied: {
    topic: string;
    questionsAsked: number;
    practiceCompleted: number;
    practiceCorrect: number;
    practiceIncorrect: number;
    practiceScore: number;
    lastStudiedAt: string;
  }[];
  recommendedNextTopics: string[];
}

type SpeechRecInstance = {
  continuous: boolean;
  interimResults: boolean;
  lang: string;
  onresult: ((e: { resultIndex: number; results: ArrayLike<{ isFinal: boolean; 0: { transcript: string } }> }) => void) | null;
  onerror: ((e: { error: string }) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
};

const MODES: { id: TutorMode; label: string; icon: React.ComponentType<{ className?: string }>; desc: string }[] = [
  { id: "learn", label: "Learn Mode", icon: BookOpen, desc: "Step-by-step explanations" },
  { id: "coding", label: "Coding Mode", icon: Code2, desc: "Debug & explain code" },
  { id: "practice", label: "Practice Mode", icon: Target, desc: "MCQs & quick quizzes" },
  { id: "exam", label: "Exam Prep", icon: GraduationCap, desc: "Revision & mock prep" },
  { id: "communication", label: "Communication", icon: MessageSquare, desc: "English & interview skills" },
  { id: "notes", label: "Notes Mode", icon: NotebookPen, desc: "Summaries & key points" },
];

const SUGGESTIONS: Record<TutorMode, string[]> = {
  learn: [
    "SQL JOIN kya hota hai? Real-life example se samjhao",
    "Explain OOP concepts step by step for beginners",
    "Internet aur HTTP request kaise kaam karta hai?",
  ],
  coding: [
    "Python me list comprehension line by line samjhao",
    "Write a clean JavaScript function to reverse a string",
    "SQL duplicate rows kaise remove karein?",
  ],
  practice: [
    "Mujhe Python basics par 3 MCQ questions do",
    "Give me 3 beginner SQL practice questions with hints",
    "Test my knowledge of REST API status codes",
  ],
  exam: [
    "DBMS exam ke liye most important topics batao",
    "Give me quick revision notes for Operating Systems",
    "Create a 5-question mock test for Computer Networks",
  ],
  communication: [
    "Interview me 'Tell me about yourself' kaise bolun?",
    "Correct my grammar: I am working here since 2 years",
    "Help me write a professional email to apply for an internship",
  ],
  notes: [
    "Data Structures ke short revision notes banao",
    "Create bullet-point notes on Normalization (1NF–3NF)",
    "Summarize Machine Learning vs Deep Learning",
  ],
};

const ALLOWED_IMAGE_TYPES = ["image/jpeg", "image/jpg", "image/png", "image/webp"];
const MAX_IMAGE_BYTES = 5 * 1024 * 1024;

export default function TutorPage() {
  const { showToast } = useToast();

  const [status, setStatus] = useState<TutorStatus | null>(null);
  const [conversations, setConversations] = useState<TutorConversation[]>([]);
  const [activeConv, setActiveConv] = useState<TutorConversation | null>(null);
  const [messages, setMessages] = useState<TutorMessage[]>([]);
  const [loadingInit, setLoadingInit] = useState(true);
  const [loadingChat, setLoadingChat] = useState(false);

  const [view, setView] = useState<"chat" | "progress">("chat");
  const [progress, setProgress] = useState<TutorProgress | null>(null);
  const [mobileSidebar, setMobileSidebar] = useState(false);

  const [mode, setMode] = useState<TutorMode>("learn");
  const [language, setLanguage] = useState<TutorLang>("hinglish");
  const [difficulty, setDifficulty] = useState<TutorDifficulty>("beginner");

  const [input, setInput] = useState("");
  const [sending, setSending] = useState(false);
  const [streamingText, setStreamingText] = useState("");

  // Image Attachment
  const [imageFile, setImageFile] = useState<File | null>(null);
  const [imagePreview, setImagePreview] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement | null>(null);

  // Voice Input & TTS
  const [listening, setListening] = useState(false);
  const [speakingId, setSpeakingId] = useState<string | null>(null);
  const recognitionRef = useRef<SpeechRecInstance | null>(null);
  const isListeningRef = useRef(false);

  // Rename / Delete / Clear
  const [renamingId, setRenamingId] = useState<string | null>(null);
  const [renameValue, setRenameValue] = useState("");
  const [confirmDeleteId, setConfirmDeleteId] = useState<string | null>(null);
  const [confirmClear, setConfirmClear] = useState(false);
  const [copiedId, setCopiedId] = useState<string | null>(null);

  const bottomRef = useRef<HTMLDivElement | null>(null);

  const loadInitial = async () => {
    try {
      const [st, convs] = await Promise.all([
        apiFetch<TutorStatus>("/api/tutor/status"),
        apiFetch<TutorConversation[]>("/api/tutor/conversations"),
      ]);
      setStatus(st);
      setConversations(convs);
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to load AI Tutor", "error");
    } finally {
      setLoadingInit(false);
    }
  };

  const loadProgress = async () => {
    try {
      const p = await apiFetch<TutorProgress>("/api/tutor/progress");
      setProgress(p);
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to load progress", "error");
    }
  };

  useEffect(() => {
    loadInitial();
    return () => {
      try { recognitionRef.current?.stop(); } catch {}
      if (typeof window !== "undefined" && "speechSynthesis" in window) {
        window.speechSynthesis.cancel();
      }
      if (imagePreview) URL.revokeObjectURL(imagePreview);
    };
  }, []);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages, streamingText]);

  const openConversation = async (id: string) => {
    setView("chat");
    setMobileSidebar(false);
    setLoadingChat(true);
    try {
      const d = await apiFetch<{
        id: string;
        title: string;
        mode: TutorMode;
        language: TutorLang;
        difficulty: TutorDifficulty;
        subject?: string;
        updatedAt: string;
        messages: TutorMessage[];
      }>(`/api/tutor/conversations/${id}`);
      setActiveConv({
        id: d.id,
        title: d.title,
        mode: d.mode,
        language: d.language,
        difficulty: d.difficulty,
        subject: d.subject,
        messageCount: d.messages.length,
        updatedAt: d.updatedAt,
      });
      setMode(d.mode);
      setLanguage(d.language);
      setDifficulty(d.difficulty);
      setMessages(d.messages);
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not open chat", "error");
    } finally {
      setLoadingChat(false);
    }
  };

  const startNewChat = (nextMode: TutorMode = mode) => {
    setView("chat");
    setMode(nextMode);
    setActiveConv(null);
    setMessages([]);
    setStreamingText("");
    setMobileSidebar(false);
  };

  const handleImageSelect = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (!ALLOWED_IMAGE_TYPES.includes(file.type)) {
      showToast("Only JPG, JPEG, PNG, and WEBP images are supported.", "error");
      return;
    }
    if (file.size > MAX_IMAGE_BYTES) {
      showToast("Image must be 5 MB or smaller.", "error");
      return;
    }
    if (imagePreview) URL.revokeObjectURL(imagePreview);
    setImageFile(file);
    setImagePreview(URL.createObjectURL(file));
    if (fileInputRef.current) fileInputRef.current.value = "";
  };

  const removeImage = () => {
    if (imagePreview) URL.revokeObjectURL(imagePreview);
    setImageFile(null);
    setImagePreview(null);
  };

  const toggleVoiceInput = () => {
    if (listening || isListeningRef.current) {
      isListeningRef.current = false;
      try { recognitionRef.current?.stop(); } catch {}
      setListening(false);
      return;
    }

    const w = window as unknown as {
      SpeechRecognition?: new () => SpeechRecInstance;
      webkitSpeechRecognition?: new () => SpeechRecInstance;
    };
    const SpeechRec = w.SpeechRecognition || w.webkitSpeechRecognition;
    if (!SpeechRec) {
      showToast("Voice input works best in Chrome or Edge. You can type your question anytime.", "warning");
      return;
    }

    try {
      const rec = new SpeechRec();
      rec.continuous = true;
      rec.interimResults = true;
      rec.lang = language === "hi" ? "hi-IN" : "en-IN";
      isListeningRef.current = true;
      setListening(true);
      recognitionRef.current = rec;

      rec.onresult = (event) => {
        let finalChunk = "";
        for (let i = event.resultIndex; i < event.results.length; i++) {
          if (event.results[i].isFinal) finalChunk += event.results[i][0].transcript + " ";
        }
        if (finalChunk) {
          setInput((prev) => (prev ? `${prev.trimEnd()} ${finalChunk.trim()}` : finalChunk.trim()));
        }
      };

      rec.onerror = (ev) => {
        if (ev.error === "no-speech" || ev.error === "aborted") return;
        isListeningRef.current = false;
        setListening(false);
        showToast(
          ev.error === "not-allowed"
            ? "Microphone permission blocked. Allow Microphone in your browser address bar."
            : ev.error === "network"
            ? "Voice-to-text server unreachable (common on Brave/VPN/adblock). Use Google Chrome or Edge, or type below."
            : `Voice error: ${ev.error}`,
          ev.error === "network" ? "warning" : "error"
        );
      };

      rec.onend = () => {
        if (isListeningRef.current) {
          try { rec.start(); } catch {}
        } else {
          setListening(false);
        }
      };

      rec.start();
    } catch {
      isListeningRef.current = false;
      setListening(false);
      showToast("Could not start microphone.", "error");
    }
  };

  const speakMessage = (msg: TutorMessage) => {
    if (typeof window === "undefined" || !("speechSynthesis" in window)) {
      showToast("Text-to-speech is not supported in this browser.", "warning");
      return;
    }
    if (speakingId === msg.id) {
      window.speechSynthesis.cancel();
      setSpeakingId(null);
      return;
    }
    window.speechSynthesis.cancel();
    const plain = msg.content
      .replace(/```[\s\S]*?```/g, " Code block shown on screen. ")
      .replace(/[*_#`>]/g, "")
      .trim();
    const utter = new SpeechSynthesisUtterance(plain);
    const voices = window.speechSynthesis.getVoices();
    const wantHindi = language === "hi" || /[\u0900-\u097F]/.test(plain);
    const chosen = wantHindi
      ? voices.find((v) => v.lang.toLowerCase().startsWith("hi-in")) || voices.find((v) => v.lang.toLowerCase().startsWith("en-in"))
      : voices.find((v) => v.lang.toLowerCase() === "en-in") || voices.find((v) => v.lang.toLowerCase().startsWith("en"));
    if (chosen) {
      utter.voice = chosen;
      utter.lang = chosen.lang;
    } else {
      utter.lang = wantHindi ? "hi-IN" : "en-IN";
    }
    utter.rate = 0.96;
    utter.onstart = () => setSpeakingId(msg.id);
    utter.onend = () => setSpeakingId(null);
    utter.onerror = () => setSpeakingId(null);
    window.speechSynthesis.speak(utter);
  };

  const sendMessage = async (overrideText?: string) => {
    const text = (overrideText ?? input).trim();
    if ((!text && !imageFile) || sending) return;

    if (listening || isListeningRef.current) {
      isListeningRef.current = false;
      try { recognitionRef.current?.stop(); } catch {}
      setListening(false);
    }

    setSending(true);
    setStreamingText("");
    setView("chat");

    try {
      let conv = activeConv;
      if (!conv) {
        conv = await apiFetch<TutorConversation>("/api/tutor/conversations", {
          method: "POST",
          body: JSON.stringify({ title: "New Chat", mode, language, difficulty }),
        });
        setActiveConv(conv);
        setConversations((prev) => [conv!, ...prev]);
      }

      const form = new FormData();
      form.append("content", text);
      form.append("mode", mode);
      form.append("language", language);
      form.append("difficulty", difficulty);
      if (imageFile) form.append("image", imageFile);

      setInput("");
      removeImage();

      const token = typeof window !== "undefined" ? localStorage.getItem("qyntra_access_token") : null;
      const resp = await fetch(`${API_BASE}/api/tutor/conversations/${conv.id}/messages/stream`, {
        method: "POST",
        headers: token ? { Authorization: `Bearer ${token}` } : {},
        body: form,
      });

      if (!resp.ok || !resp.body) {
        throw new Error(`Request failed (${resp.status}). Please try again.`);
      }

      const reader = resp.body.getReader();
      const decoder = new TextDecoder();
      let buffer = "";
      let accumulated = "";

      while (true) {
        const { done, value } = await reader.read();
        if (done) break;
        buffer += decoder.decode(value, { stream: true });
        const events = buffer.split("\n\n");
        buffer = events.pop() || "";

        for (const rawEvent of events) {
          const line = rawEvent.trim();
          if (!line.startsWith("data:")) continue;
          const payload = line.slice(5).trim();
          if (!payload) continue;
          try {
            const evt = JSON.parse(payload);
            if (evt.type === "meta") {
              if (evt.userMessage) {
                setMessages((prev) => [...prev, evt.userMessage]);
              }
              if (evt.conversationTitle && conv) {
                const updatedTitle = evt.conversationTitle as string;
                setActiveConv((prev) => (prev ? { ...prev, title: updatedTitle } : prev));
                setConversations((prev) =>
                  prev.map((c) => (c.id === conv!.id ? { ...c, title: updatedTitle, updatedAt: new Date().toISOString() } : c))
                );
              }
              if (typeof evt.dailyUsed === "number") {
                setStatus((prev) => (prev ? { ...prev, dailyUsed: evt.dailyUsed, dailyLimit: evt.dailyLimit } : prev));
              }
            } else if (evt.type === "chunk" && evt.text) {
              accumulated += evt.text;
              setStreamingText(accumulated);
            } else if (evt.type === "done" && evt.assistantMessage) {
              setStreamingText("");
              setMessages((prev) => [...prev, evt.assistantMessage]);
            } else if (evt.type === "error") {
              setStreamingText("");
              showToast(evt.text || "Limit reached", "warning");
            }
          } catch {
            // skip malformed SSE chunk
          }
        }
      }
    } catch (err) {
      setStreamingText("");
      showToast(err instanceof Error ? err.message : "Failed to send message", "error");
    } finally {
      setSending(false);
    }
  };

  const regenerate = async (msgId: string) => {
    setSending(true);
    try {
      const updated = await apiFetch<TutorMessage>(`/api/tutor/messages/${msgId}/regenerate`, {
        method: "POST",
      });
      setMessages((prev) => prev.map((m) => (m.id === msgId ? updated : m)));
      showToast("Response regenerated.", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not regenerate", "error");
    } finally {
      setSending(false);
    }
  };

  const copyMessage = async (msg: TutorMessage) => {
    try {
      await navigator.clipboard.writeText(msg.content);
      setCopiedId(msg.id);
      setTimeout(() => setCopiedId(null), 1600);
    } catch {
      showToast("Could not copy", "error");
    }
  };

  const saveRename = async (id: string) => {
    if (!renameValue.trim()) {
      setRenamingId(null);
      return;
    }
    try {
      const updated = await apiFetch<TutorConversation>(`/api/tutor/conversations/${id}`, {
        method: "PATCH",
        body: JSON.stringify({ title: renameValue.trim() }),
      });
      setConversations((prev) => prev.map((c) => (c.id === id ? updated : c)));
      if (activeConv?.id === id) setActiveConv(updated);
      setRenamingId(null);
      showToast("Chat renamed.", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Rename failed", "error");
    }
  };

  const deleteConversation = async (id: string) => {
    try {
      await apiFetch(`/api/tutor/conversations/${id}`, { method: "DELETE" });
      setConversations((prev) => prev.filter((c) => c.id !== id));
      if (activeConv?.id === id) {
        setActiveConv(null);
        setMessages([]);
      }
      setConfirmDeleteId(null);
      showToast("Conversation deleted.", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Delete failed", "error");
    }
  };

  const clearActiveChat = async () => {
    if (!activeConv) return;
    try {
      await apiFetch(`/api/tutor/conversations/${activeConv.id}/messages`, { method: "DELETE" });
      setMessages([]);
      setConfirmClear(false);
      showToast("Chat cleared.", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Clear failed", "error");
    }
  };

  const sidebarPanel = (
    <div className="flex flex-col h-full">
      <div className="p-3 border-b border-[var(--border-color)] flex items-center justify-between gap-2">
        <button
          type="button"
          onClick={() => startNewChat(mode)}
          className="flex-1 inline-flex items-center justify-center gap-2 px-3 py-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#6D28D9] text-white text-xs font-semibold shadow-sm hover:opacity-95 cursor-pointer"
        >
          <Plus className="w-4 h-4" /> New Chat
        </button>
        <button type="button" onClick={() => setMobileSidebar(false)} className="lg:hidden p-2 rounded-lg hover:bg-[var(--bg-elevated)]">
          <X className="w-4 h-4" />
        </button>
      </div>

      <div className="flex-1 overflow-y-auto p-3 space-y-5">
        {/* Learning Modes */}
        <div>
          <div className="px-2 text-[10px] font-bold uppercase tracking-wider text-[var(--text-secondary)] mb-2">
            Learning Modes
          </div>
          <div className="space-y-1">
            {MODES.map((m) => {
              const active = view === "chat" && mode === m.id;
              return (
                <button
                  key={m.id}
                  type="button"
                  onClick={() => {
                    setView("chat");
                    setMode(m.id);
                    setMobileSidebar(false);
                  }}
                  className={`w-full flex items-center gap-2.5 px-2.5 py-2 rounded-xl text-left text-xs transition-all cursor-pointer ${
                    active
                      ? "bg-[#7C3AED]/15 text-[#7C3AED] dark:text-[#22D3EE] border border-[#7C3AED]/30 font-semibold"
                      : "text-[var(--text-secondary)] hover:bg-[var(--bg-elevated)] hover:text-[var(--text-primary)]"
                  }`}
                >
                  <m.icon className="w-4 h-4 shrink-0" />
                  <span className="truncate">{m.label}</span>
                </button>
              );
            })}
            <button
              type="button"
              onClick={() => {
                setView("progress");
                setMobileSidebar(false);
                loadProgress();
              }}
              className={`w-full flex items-center gap-2.5 px-2.5 py-2 rounded-xl text-left text-xs transition-all cursor-pointer ${
                view === "progress"
                  ? "bg-[#10B981]/15 text-[#10B981] border border-[#10B981]/30 font-semibold"
                  : "text-[var(--text-secondary)] hover:bg-[var(--bg-elevated)] hover:text-[var(--text-primary)]"
              }`}
            >
              <BarChart3 className="w-4 h-4 shrink-0" />
              <span>Learning Progress</span>
            </button>
          </div>
        </div>

        {/* Recent Chats */}
        <div>
          <div className="px-2 text-[10px] font-bold uppercase tracking-wider text-[var(--text-secondary)] mb-2">
            Recent Chats ({conversations.length})
          </div>
          {conversations.length === 0 ? (
            <p className="px-2 text-xs text-[var(--text-secondary)]">No chats yet. Ask your first doubt!</p>
          ) : (
            <div className="space-y-1">
              {conversations.map((c) => (
                <div
                  key={c.id}
                  className={`group flex items-center gap-1 px-2 py-1.5 rounded-xl text-xs transition-colors ${
                    activeConv?.id === c.id ? "bg-[var(--bg-elevated)] border border-[var(--border-color)]" : "hover:bg-[var(--bg-elevated)]"
                  }`}
                >
                  {renamingId === c.id ? (
                    <form
                      onSubmit={(e) => {
                        e.preventDefault();
                        saveRename(c.id);
                      }}
                      className="flex-1 flex items-center gap-1"
                    >
                      <input
                        value={renameValue}
                        onChange={(e) => setRenameValue(e.target.value)}
                        autoFocus
                        className="flex-1 min-w-0 px-2 py-1 rounded-md bg-[var(--bg-primary)] border border-[#7C3AED] text-xs"
                      />
                      <button type="submit" className="p-1 text-[#10B981]"><Check className="w-3.5 h-3.5" /></button>
                    </form>
                  ) : (
                    <>
                      <button
                        type="button"
                        onClick={() => openConversation(c.id)}
                        className="flex-1 min-w-0 text-left truncate py-0.5 cursor-pointer"
                        title={c.title}
                      >
                        {c.title}
                      </button>
                      <button
                        type="button"
                        onClick={() => {
                          setRenamingId(c.id);
                          setRenameValue(c.title);
                        }}
                        className="opacity-0 group-hover:opacity-100 p-1 text-[var(--text-secondary)] hover:text-[#06B6D4] cursor-pointer"
                        title="Rename"
                      >
                        <Edit3 className="w-3 h-3" />
                      </button>
                      <button
                        type="button"
                        onClick={() => setConfirmDeleteId(c.id)}
                        className="opacity-0 group-hover:opacity-100 p-1 text-[var(--text-secondary)] hover:text-red-400 cursor-pointer"
                        title="Delete"
                      >
                        <Trash2 className="w-3 h-3" />
                      </button>
                    </>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
      </div>

      {/* Free Tier Info */}
      <div className="p-3 border-t border-[var(--border-color)]">
        <div className="rounded-xl bg-[#10B981]/10 border border-[#10B981]/25 p-2.5 text-[11px] space-y-1">
          <div className="font-bold text-[#10B981] flex items-center gap-1.5">
            <Sparkles className="w-3.5 h-3.5" /> 100% Free AI Tutor
          </div>
          {status && (
            <div className="text-[var(--text-secondary)]">
              Today: {status.dailyUsed} / {status.dailyLimit} msgs
            </div>
          )}
        </div>
      </div>
    </div>
  );

  return (
    <DashboardShell>
      {loadingInit ? (
        <LoadingSkeleton rows={4} />
      ) : (
        <div className="surface-card rounded-2xl overflow-hidden flex h-[calc(100vh-8.5rem)] min-h-[560px]">
          {/* Desktop Tutor Sidebar */}
          <aside className="hidden lg:block w-64 shrink-0 border-r border-[var(--border-color)] bg-[var(--bg-secondary)]">
            {sidebarPanel}
          </aside>

          {/* Mobile Drawer */}
          {mobileSidebar && (
            <div className="fixed inset-0 z-50 lg:hidden flex">
              <div className="fixed inset-0 bg-black/50" onClick={() => setMobileSidebar(false)} />
              <div className="relative w-72 max-w-[85vw] bg-[var(--bg-secondary)] h-full shadow-2xl">
                {sidebarPanel}
              </div>
            </div>
          )}

          {/* Main Area */}
          <div className="flex-1 flex flex-col min-w-0 bg-[var(--bg-primary)]">
            {/* Top Toolbar */}
            <div className="px-4 py-3 border-b border-[var(--border-color)] bg-[var(--bg-secondary)] flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-2.5 min-w-0">
                <button
                  type="button"
                  onClick={() => setMobileSidebar(true)}
                  className="lg:hidden p-2 rounded-lg border border-[var(--border-color)]"
                  aria-label="Open tutor menu"
                >
                  <Menu className="w-4 h-4" />
                </button>
                <div className="w-8 h-8 rounded-xl bg-gradient-to-br from-[#7C3AED] to-[#06B6D4] text-white flex items-center justify-center shrink-0">
                  <GraduationCap className="w-4 h-4" />
                </div>
                <div className="min-w-0">
                  <h1 className="font-bold text-sm truncate">
                    {view === "progress" ? "Personal Learning Progress" : activeConv?.title || "QYNTRA AI Tutor"}
                  </h1>
                  <p className="text-[11px] text-[var(--text-secondary)] truncate">
                    {MODES.find((m) => m.id === mode)?.label} • {status?.model || "gemini-2.5-flash"}
                  </p>
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-2">
                <div className="inline-flex items-center gap-1 px-2 py-1 rounded-lg bg-[var(--bg-elevated)] border border-[var(--border-color)] text-xs">
                  <Languages className="w-3.5 h-3.5 text-[#06B6D4]" />
                  <select
                    value={language}
                    onChange={(e) => setLanguage(e.target.value as TutorLang)}
                    className="bg-transparent text-xs font-medium focus:outline-none cursor-pointer"
                  >
                    <option value="hinglish">Hinglish</option>
                    <option value="hi">हिन्दी (Hindi)</option>
                    <option value="en">English</option>
                  </select>
                </div>

                <select
                  value={difficulty}
                  onChange={(e) => setDifficulty(e.target.value as TutorDifficulty)}
                  className="px-2.5 py-1.5 rounded-lg bg-[var(--bg-elevated)] border border-[var(--border-color)] text-xs font-medium focus:outline-none cursor-pointer"
                >
                  <option value="beginner">Beginner</option>
                  <option value="intermediate">Intermediate</option>
                  <option value="advanced">Advanced</option>
                </select>

                {activeConv && view === "chat" && messages.length > 0 && (
                  <button
                    type="button"
                    onClick={() => setConfirmClear(true)}
                    className="px-2.5 py-1.5 rounded-lg border border-[var(--border-color)] text-xs text-[var(--text-secondary)] hover:text-red-400 cursor-pointer"
                    title="Clear chat"
                  >
                    Clear
                  </button>
                )}
              </div>
            </div>

            {/* Config Warning Banner if Gemini:ApiKey missing */}
            {status && !status.aiConfigured && (
              <div className="mx-4 mt-3 p-3 rounded-xl border border-amber-500/30 bg-amber-500/10 text-xs text-amber-400 flex items-start gap-2">
                <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
                <span>{status.configNotice}</span>
              </div>
            )}

            {/* Body */}
            {view === "progress" ? (
              <div className="flex-1 overflow-y-auto p-5 space-y-6">
                {!progress ? (
                  <LoadingSkeleton rows={3} />
                ) : (
                  <>
                    <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
                      {[
                        { label: "Questions Asked", val: progress.totalQuestionsAsked },
                        { label: "Topics Studied", val: progress.topicsStudied },
                        { label: "Practice Accuracy", val: `${progress.overallPracticeAccuracy}%` },
                        { label: "Daily Streak", val: `${progress.dailyStreak} days` },
                      ].map((k) => (
                        <div key={k.label} className="surface-card rounded-2xl p-4">
                          <div className="text-xs text-[var(--text-secondary)]">{k.label}</div>
                          <div className="text-2xl font-bold mt-1">{k.val}</div>
                        </div>
                      ))}
                    </div>

                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                      <div className="surface-card rounded-2xl p-5 space-y-3">
                        <h3 className="font-bold text-sm">Recently Studied Topics</h3>
                        {progress.recentlyStudied.length === 0 ? (
                          <p className="text-xs text-[var(--text-secondary)]">Start asking questions to track your progress!</p>
                        ) : (
                          <div className="space-y-2">
                            {progress.recentlyStudied.map((t) => (
                              <div key={t.topic} className="p-3 rounded-xl bg-[var(--bg-elevated)] flex items-center justify-between text-xs">
                                <div>
                                  <div className="font-semibold">{t.topic}</div>
                                  <div className="text-[var(--text-secondary)]">
                                    {t.questionsAsked} questions • {t.practiceCompleted} practiced
                                  </div>
                                </div>
                                <span className="font-bold text-[#06B6D4]">{t.practiceScore}%</span>
                              </div>
                            ))}
                          </div>
                        )}
                      </div>

                      <div className="surface-card rounded-2xl p-5 space-y-3">
                        <h3 className="font-bold text-sm">Recommended Next Steps</h3>
                        <ul className="space-y-2 text-xs text-[var(--text-secondary)]">
                          {progress.recommendedNextTopics.map((rec, i) => (
                            <li key={i} className="p-3 rounded-xl bg-[var(--bg-elevated)] flex items-start gap-2">
                              <Sparkles className="w-3.5 h-3.5 text-[#7C3AED] shrink-0 mt-0.5" />
                              <span>{rec}</span>
                            </li>
                          ))}
                        </ul>
                      </div>
                    </div>
                  </>
                )}
              </div>
            ) : (
              <>
                {/* Messages Area */}
                <div className="flex-1 overflow-y-auto px-4 py-5 space-y-4">
                  {loadingChat ? (
                    <LoadingSkeleton rows={3} />
                  ) : messages.length === 0 && !streamingText ? (
                    <div className="max-w-2xl mx-auto py-8 text-center space-y-6">
                      <div className="w-16 h-16 mx-auto rounded-2xl bg-gradient-to-br from-[#7C3AED] to-[#06B6D4] text-white flex items-center justify-center shadow-lg shadow-[#7C3AED]/25">
                        <GraduationCap className="w-8 h-8" />
                      </div>
                      <div className="space-y-2">
                        <h2 className="text-xl sm:text-2xl font-bold">Hello! Welcome to QYNTRA AI Tutor.</h2>
                        <p className="text-sm text-[var(--text-secondary)] leading-relaxed max-w-lg mx-auto">
                          I am your personal AI learning assistant. Ask me anything, learn new skills, understand difficult topics, practice coding, or prepare for exams.
                        </p>
                        <p className="text-sm font-semibold text-[#7C3AED] dark:text-[#22D3EE]">
                          Aaj kya seekhna chahoge?
                        </p>
                      </div>

                      <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 pt-2">
                        {SUGGESTIONS[mode].map((prompt) => (
                          <button
                            key={prompt}
                            type="button"
                            onClick={() => sendMessage(prompt)}
                            className="p-3.5 rounded-2xl surface-card text-left text-xs font-medium hover:border-[#7C3AED]/50 transition-all cursor-pointer leading-relaxed"
                          >
                            {prompt}
                          </button>
                        ))}
                      </div>
                    </div>
                  ) : (
                    messages.map((msg) => (
                      <div
                        key={msg.id}
                        className={`flex ${msg.role === "user" ? "justify-end" : "justify-start"}`}
                      >
                        <div
                          className={`max-w-[90%] sm:max-w-[80%] rounded-2xl px-4 py-3 ${
                            msg.role === "user"
                              ? "bg-gradient-to-r from-[#7C3AED] to-[#6D28D9] text-white"
                              : msg.isError
                              ? "surface-card border-amber-500/40 bg-amber-500/10"
                              : "surface-card"
                          }`}
                        >
                          {msg.hasImage && (
                            <div className="inline-flex items-center gap-1.5 px-2.5 py-1 rounded-lg bg-black/20 text-[11px] mb-2">
                              <FileText className="w-3.5 h-3.5" />
                              {msg.attachmentName || "Uploaded image"}
                            </div>
                          )}

                          {msg.role === "user" ? (
                            <p className="text-sm whitespace-pre-wrap leading-relaxed">{msg.content}</p>
                          ) : (
                            <TutorMarkdown content={msg.content} />
                          )}

                          {msg.role === "assistant" && (
                            <div className="flex flex-wrap items-center gap-2 mt-2.5 pt-2 border-t border-[var(--border-color)] text-[11px] text-[var(--text-secondary)]">
                              <button
                                type="button"
                                onClick={() => copyMessage(msg)}
                                className="inline-flex items-center gap-1 hover:text-[var(--text-primary)] cursor-pointer"
                              >
                                {copiedId === msg.id ? <Check className="w-3 h-3 text-[#10B981]" /> : <Copy className="w-3 h-3" />}
                                {copiedId === msg.id ? "Copied" : "Copy"}
                              </button>
                              <button
                                type="button"
                                onClick={() => speakMessage(msg)}
                                className="inline-flex items-center gap-1 hover:text-[#06B6D4] cursor-pointer"
                              >
                                {speakingId === msg.id ? <VolumeX className="w-3 h-3 text-[#06B6D4]" /> : <Volume2 className="w-3 h-3" />}
                                {speakingId === msg.id ? "Stop" : "Listen"}
                              </button>
                              <button
                                type="button"
                                disabled={sending}
                                onClick={() => regenerate(msg.id)}
                                className="inline-flex items-center gap-1 hover:text-[#7C3AED] disabled:opacity-40 cursor-pointer"
                              >
                                <RefreshCw className="w-3 h-3" /> Regenerate
                              </button>
                            </div>
                          )}
                        </div>
                      </div>
                    ))
                  )}

                  {/* Live Streaming Bubble */}
                  {(sending || streamingText) && (
                    <div className="flex justify-start">
                      <div className="max-w-[90%] sm:max-w-[80%] rounded-2xl px-4 py-3 surface-card">
                        {streamingText ? (
                          <TutorMarkdown content={streamingText} />
                        ) : (
                          <div className="flex items-center gap-1.5 text-xs text-[var(--text-secondary)] py-1">
                            <span className="w-2 h-2 rounded-full bg-[#7C3AED] animate-bounce" />
                            <span className="w-2 h-2 rounded-full bg-[#06B6D4] animate-bounce [animation-delay:0.15s]" />
                            <span className="w-2 h-2 rounded-full bg-[#10B981] animate-bounce [animation-delay:0.3s]" />
                            <span className="ml-2">QYNTRA AI Tutor is thinking...</span>
                          </div>
                        )}
                      </div>
                    </div>
                  )}

                  <div ref={bottomRef} />
                </div>

                {/* Input Composer */}
                <div className="p-3 sm:p-4 border-t border-[var(--border-color)] bg-[var(--bg-secondary)] space-y-2">
                  {imagePreview && (
                    <div className="inline-flex items-center gap-2 p-2 rounded-xl bg-[var(--bg-elevated)] border border-[var(--border-color)]">
                      <img src={imagePreview} alt="Upload preview" className="w-12 h-12 object-cover rounded-lg" />
                      <div className="text-xs max-w-[160px] truncate">
                        <div className="font-medium truncate">{imageFile?.name}</div>
                        <div className="text-[10px] text-[var(--text-secondary)]">
                          {imageFile ? `${(imageFile.size / 1024).toFixed(0)} KB` : ""}
                        </div>
                      </div>
                      <button type="button" onClick={removeImage} className="p-1 rounded-lg hover:bg-red-500/15 text-red-400 cursor-pointer">
                        <X className="w-4 h-4" />
                      </button>
                    </div>
                  )}

                  <div className="flex items-end gap-2">
                    <input
                      ref={fileInputRef}
                      type="file"
                      accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp"
                      onChange={handleImageSelect}
                      className="hidden"
                    />
                    <button
                      type="button"
                      onClick={() => fileInputRef.current?.click()}
                      className="p-2.5 rounded-xl border border-[var(--border-color)] bg-[var(--bg-primary)] hover:border-[#06B6D4] text-[var(--text-secondary)] hover:text-[#06B6D4] cursor-pointer shrink-0"
                      title="Upload image (JPG, PNG, WEBP, max 5MB)"
                    >
                      <ImagePlus className="w-4 h-4" />
                    </button>

                    <button
                      type="button"
                      onClick={toggleVoiceInput}
                      className={`p-2.5 rounded-xl border cursor-pointer shrink-0 ${
                        listening
                          ? "border-[#10B981] bg-[#10B981]/20 text-[#10B981]"
                          : "border-[var(--border-color)] bg-[var(--bg-primary)] hover:border-[#7C3AED] text-[var(--text-secondary)] hover:text-[#7C3AED]"
                      }`}
                      title={listening ? "Stop voice input" : "Speak question"}
                    >
                      {listening ? <MicOff className="w-4 h-4" /> : <Mic className="w-4 h-4" />}
                    </button>

                    <textarea
                      rows={1}
                      value={input}
                      onChange={(e) => setInput(e.target.value)}
                      onKeyDown={(e) => {
                        if (e.key === "Enter" && !e.shiftKey) {
                          e.preventDefault();
                          sendMessage();
                        }
                      }}
                      placeholder={
                        language === "hi"
                          ? "अपना सवाल हिंदी या English में पूछें..."
                          : language === "en"
                          ? "Ask any question, paste code, or upload an image..."
                          : "Apna doubt Hindi, English, ya Hinglish mein poochho..."
                      }
                      className="flex-1 min-w-0 resize-none max-h-36 px-3.5 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                    />

                    <button
                      type="button"
                      disabled={sending || (!input.trim() && !imageFile)}
                      onClick={() => sendMessage()}
                      className="p-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white disabled:opacity-40 cursor-pointer shrink-0"
                      aria-label="Send message"
                    >
                      <Send className="w-4 h-4" />
                    </button>
                  </div>
                </div>
              </>
            )}
          </div>
        </div>
      )}

      <ConfirmDialog
        open={Boolean(confirmDeleteId)}
        title="Delete Conversation"
        message="Are you sure you want to delete this chat history permanently?"
        confirmLabel="Delete"
        onCancel={() => setConfirmDeleteId(null)}
        onConfirm={() => confirmDeleteId && deleteConversation(confirmDeleteId)}
      />

      <ConfirmDialog
        open={confirmClear}
        title="Clear Chat Messages"
        message="Clear all messages inside this conversation?"
        confirmLabel="Clear"
        onCancel={() => setConfirmClear(false)}
        onConfirm={clearActiveChat}
      />
    </DashboardShell>
  );
}
