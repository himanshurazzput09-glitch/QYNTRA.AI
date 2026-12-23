"use client";

import React, { useEffect, useRef, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { ConfirmDialog, LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import {
  AlertTriangle,
  ArrowLeft,
  BarChart3,
  BookOpenCheck,
  CheckCircle2,
  Clock,
  Languages,
  MessageCircle,
  MessageCircleHeart,
  Mic,
  MicOff,
  Play,
  Presentation,
  Send,
  Sparkles,
  Square,
  Timer,
  Trash2,
  UserCheck,
  Volume2,
  VolumeX,
} from "lucide-react";

type CoachMode = "conversation" | "voice" | "pronunciation" | "grammar" | "confidence" | "interview" | "public_speaking";
type CoachLevel = "beginner" | "intermediate" | "advanced";
type CoachLang = "hinglish" | "hi" | "en";

interface CoachStatus {
  aiConfigured: boolean;
  model: string;
  dailyUsed: number;
  dailyLimit: number;
  isFreeForAllStudents: boolean;
  configNotice?: string;
}

interface CoachSession {
  id: string;
  mode: CoachMode;
  topic: string;
  level: CoachLevel;
  language: CoachLang;
  status: string;
  durationSeconds: number;
  turnsCount: number;
  vocabularyCount: number;
  grammarEstimateAvg: number;
  feedbackSummary?: string;
  createdAt: string;
  completedAt?: string;
}

interface CoachTurn {
  id: string;
  sessionId: string;
  role: "user" | "coach";
  originalText: string;
  correctedText?: string;
  hasCorrection: boolean;
  mistakeExplanation?: string;
  vocabularyTips: string[];
  practiceExamples: string[];
  pronunciationTip?: string;
  fluencyNote?: string;
  nextExercise?: string;
  grammarEstimate?: number;
  wasVoiceInput: boolean;
  wordCount: number;
  isError: boolean;
  createdAt: string;
}

interface CoachProgress {
  totalSessions: number;
  completedSessions: number;
  totalSpeakingSeconds: number;
  totalWordsSpoken: number;
  vocabularyLearned: number;
  avgGrammarEstimate: number;
  speakingStreak: number;
  dailyUsed: number;
  dailyLimit: number;
  recentSessions: CoachSession[];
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

const MODES: {
  id: CoachMode;
  label: string;
  desc: string;
  icon: React.ComponentType<{ className?: string }>;
  topics: string[];
}[] = [
  {
    id: "conversation",
    label: "Daily English Conversation",
    desc: "Friendly everyday chats without hesitation.",
    icon: MessageCircle,
    topics: ["Introducing Yourself", "Talking with Friends", "Shopping & Travelling", "College & Work Day", "Daily Routine"],
  },
  {
    id: "voice",
    label: "Voice Speaking Practice",
    desc: "Speak via mic, review transcript, get fixes.",
    icon: Mic,
    topics: ["My Favourite Hobby", "Describe Your Hometown", "Weekend Plans", "My Career Goal"],
  },
  {
    id: "pronunciation",
    label: "Pronunciation Coach",
    desc: "Break down tricky sounds in Hindi & English.",
    icon: Volume2,
    topics: ["Common Daily Words", "V vs W & Th Sounds", "Silent Letters", "Professional Terms"],
  },
  {
    id: "grammar",
    label: "Grammar Correction",
    desc: "Original vs corrected + simple explanations.",
    icon: BookOpenCheck,
    topics: ["Tenses (Past/Present/Future)", "Prepositions (in/on/at)", "Articles (a/an/the)", "Free Sentence Check"],
  },
  {
    id: "confidence",
    label: "Confidence Builder",
    desc: "30s, 1m & 2m timed speaking drills.",
    icon: Timer,
    topics: ["Think in English (30s)", "My Role Model (1 min)", "Why Hire Me (1 min)", "Future of AI (2 min)"],
  },
  {
    id: "interview",
    label: "Interview Practice",
    desc: "HR, job & college admission simulations.",
    icon: UserCheck,
    topics: ["HR Self-Introduction", "Job Interview", "College Admission", "Strengths & Weaknesses"],
  },
  {
    id: "public_speaking",
    label: "Public Speaking Practice",
    desc: "Structure clear hooks, points & closings.",
    icon: Presentation,
    topics: ["Impact of Social Media", "Importance of Time", "My Biggest Lesson", "Leadership Skills"],
  },
];

export default function CommunicationCoachPage() {
  const { showToast } = useToast();

  const [status, setStatus] = useState<CoachStatus | null>(null);
  const [progress, setProgress] = useState<CoachProgress | null>(null);
  const [loading, setLoading] = useState(true);
  const [view, setView] = useState<"home" | "session" | "progress">("home");

  const [selectedMode, setSelectedMode] = useState<CoachMode>("conversation");
  const [selectedTopic, setSelectedTopic] = useState("Introducing Yourself");
  const [targetSkills, setTargetSkills] = useState("");
  const [level, setLevel] = useState<CoachLevel>("beginner");
  const [language, setLanguage] = useState<CoachLang>("hinglish");
  const [autoVoice, setAutoVoice] = useState(true);
  const [autoMic, setAutoMic] = useState(true);

  const [activeSession, setActiveSession] = useState<CoachSession | null>(null);
  const [turns, setTurns] = useState<CoachTurn[]>([]);
  const [input, setInput] = useState("");
  const [usedVoice, setUsedVoice] = useState(false);
  const [sending, setSending] = useState(false);
  const [sessionSeconds, setSessionSeconds] = useState(0);

  // Confidence speaking timer (30/60/120s)
  const [drillLeft, setDrillLeft] = useState(0);
  const [drillRunning, setDrillRunning] = useState(false);

  // Voice Input & Playback
  const [listening, setListening] = useState(false);
  const [speakingText, setSpeakingText] = useState<string | null>(null);
  const recognitionRef = useRef<SpeechRecInstance | null>(null);
  const isListeningRef = useRef(false);
  const autoMicRef = useRef(true);
  const autoVoiceRef = useRef(true);
  const userMutedMicRef = useRef(false);
  const activeSessionRef = useRef<CoachSession | null>(null);
  const viewRef = useRef<"home" | "session" | "progress">("home");
  const autoMicTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  const [deleteId, setDeleteId] = useState<string | null>(null);
  const bottomRef = useRef<HTMLDivElement | null>(null);

  const loadData = async () => {
    try {
      const [st, pr] = await Promise.all([
        apiFetch<CoachStatus>("/api/coach/status"),
        apiFetch<CoachProgress>("/api/coach/progress"),
      ]);
      setStatus(st);
      setProgress(pr);
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to load Communication Coach", "error");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    autoMicRef.current = autoMic;
  }, [autoMic]);

  useEffect(() => {
    autoVoiceRef.current = autoVoice;
  }, [autoVoice]);

  useEffect(() => {
    activeSessionRef.current = activeSession;
  }, [activeSession]);

  useEffect(() => {
    viewRef.current = view;
  }, [view]);

  useEffect(() => {
    loadData();
    return () => {
      if (autoMicTimerRef.current) clearTimeout(autoMicTimerRef.current);
      isListeningRef.current = false;
      try { recognitionRef.current?.stop(); } catch {}
      if (typeof window !== "undefined" && "speechSynthesis" in window) {
        window.speechSynthesis.cancel();
      }
    };
  }, []);

  useEffect(() => {
    if (view !== "session" || activeSession?.status === "Completed") return;
    const t = setInterval(() => setSessionSeconds((s) => s + 1), 1000);
    return () => clearInterval(t);
  }, [view, activeSession?.status]);

  useEffect(() => {
    if (!drillRunning || drillLeft <= 0) {
      if (drillRunning && drillLeft === 0) {
        setDrillRunning(false);
        showToast("Great job finishing the speaking timer! Review your text and tap Send.", "success");
      }
      return;
    }
    const t = setTimeout(() => setDrillLeft((d) => d - 1), 1000);
    return () => clearTimeout(t);
  }, [drillRunning, drillLeft]);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [turns]);

  const currentModeObj = MODES.find((m) => m.id === selectedMode) || MODES[0];

  const startPractice = async (modeOverride?: CoachMode, topicOverride?: string) => {
    const m = modeOverride ?? selectedMode;
    const t = topicOverride ?? selectedTopic;
    setSending(true);
    try {
      const detail = await apiFetch<{ session: CoachSession; turns: CoachTurn[] }>("/api/coach/sessions", {
        method: "POST",
        body: JSON.stringify({ mode: m, topic: t, level, language, targetSkills: targetSkills.trim() || null }),
      });
      setActiveSession(detail.session);
      activeSessionRef.current = detail.session;
      setTurns(detail.turns);
      setSessionSeconds(0);
      setInput("");
      setUsedVoice(false);
      setDrillLeft(0);
      setDrillRunning(false);
      userMutedMicRef.current = false;
      viewRef.current = "session";
      setView("session");
      if (autoVoiceRef.current && detail.turns[0]) {
        setTimeout(() => speak(detail.turns[0].originalText, language, true), 250);
      } else if (autoMicRef.current) {
        autoStartMicSoon();
      }
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not start session", "error");
    } finally {
      setSending(false);
    }
  };

  const openSession = async (id: string) => {
    setSending(true);
    try {
      const detail = await apiFetch<{ session: CoachSession; turns: CoachTurn[] }>(`/api/coach/sessions/${id}`);
      setActiveSession(detail.session);
      setTurns(detail.turns);
      setSessionSeconds(detail.session.durationSeconds);
      setView("session");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not open session", "error");
    } finally {
      setSending(false);
    }
  };

  const stopMicOnly = () => {
    if (autoMicTimerRef.current) {
      clearTimeout(autoMicTimerRef.current);
      autoMicTimerRef.current = null;
    }
    isListeningRef.current = false;
    try { recognitionRef.current?.stop(); } catch {}
    setListening(false);
  };

  const autoStartMicSoon = () => {
    if (autoMicTimerRef.current) clearTimeout(autoMicTimerRef.current);
    autoMicTimerRef.current = setTimeout(() => {
      autoMicTimerRef.current = null;
      if (
        viewRef.current === "session" &&
        activeSessionRef.current &&
        activeSessionRef.current.status !== "Completed" &&
        autoMicRef.current &&
        !userMutedMicRef.current &&
        !isListeningRef.current
      ) {
        toggleMic(true);
      }
    }, 350);
  };

  const toggleMic = (isAuto = false) => {
    if (listening || isListeningRef.current) {
      if (isAuto) return;
      userMutedMicRef.current = true;
      stopMicOnly();
      return;
    }

    if (!isAuto) {
      userMutedMicRef.current = false;
    }

    const w = window as unknown as {
      SpeechRecognition?: new () => SpeechRecInstance;
      webkitSpeechRecognition?: new () => SpeechRecInstance;
    };
    const SpeechRec = w.SpeechRecognition || w.webkitSpeechRecognition;
    if (!SpeechRec) {
      if (!isAuto) {
        showToast("Voice input works best in Chrome or Edge. You can type below anytime.", "warning");
      }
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
          setUsedVoice(true);
          setInput((prev) => (prev ? `${prev.trimEnd()} ${finalChunk.trim()}` : finalChunk.trim()));
        }
      };

      rec.onerror = (ev) => {
        if (ev.error === "no-speech" || ev.error === "aborted") return;
        if (ev.error === "not-allowed") {
          userMutedMicRef.current = true;
        }
        isListeningRef.current = false;
        setListening(false);
        showToast(
          ev.error === "not-allowed"
            ? "Microphone blocked. Allow Microphone in your browser address bar."
            : ev.error === "network"
            ? "Voice-to-text server unreachable (common on Brave/VPN/adblock). Use Google Chrome or Edge, or type below."
            : `Mic error: ${ev.error}`,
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
      if (!isAuto) {
        showToast("Could not start microphone.", "error");
      }
    }
  };

  const speak = (text: string, langOverride?: string, autoListenAfter = false) => {
    if (typeof window === "undefined" || !("speechSynthesis" in window)) {
      if (!autoListenAfter) {
        showToast("Text-to-speech not supported in this browser.", "warning");
      } else {
        autoStartMicSoon();
      }
      return;
    }
    if (speakingText === text) {
      window.speechSynthesis.cancel();
      setSpeakingText(null);
      return;
    }
    if (isListeningRef.current) {
      stopMicOnly();
    }
    window.speechSynthesis.cancel();
    const clean = text.replace(/[*_#`]/g, "").trim();
    const utter = new SpeechSynthesisUtterance(clean);
    const voices = window.speechSynthesis.getVoices();
    const preferHi = langOverride === "hi" || /[\u0900-\u097F]/.test(clean);
    const chosen = preferHi
      ? voices.find((v) => v.lang.toLowerCase().startsWith("hi-in")) || voices.find((v) => v.lang.toLowerCase().startsWith("en-in"))
      : voices.find((v) => v.lang.toLowerCase() === "en-in") || voices.find((v) => v.lang.toLowerCase().startsWith("en"));
    if (chosen) {
      utter.voice = chosen;
      utter.lang = chosen.lang;
    } else {
      utter.lang = preferHi ? "hi-IN" : "en-IN";
    }
    utter.rate = 0.94;
    utter.onstart = () => setSpeakingText(text);
    utter.onend = () => {
      setSpeakingText(null);
      if (autoListenAfter) {
        autoStartMicSoon();
      }
    };
    utter.onerror = () => {
      setSpeakingText(null);
      if (autoListenAfter) {
        autoStartMicSoon();
      }
    };
    window.speechSynthesis.speak(utter);
  };

  const sendTurn = async () => {
    if (!activeSession || !input.trim() || sending) return;
    if (listening || isListeningRef.current) {
      isListeningRef.current = false;
      try { recognitionRef.current?.stop(); } catch {}
      setListening(false);
    }

    setSending(true);
    try {
      const res = await apiFetch<{
        session: CoachSession;
        userTurn: CoachTurn;
        coachTurn: CoachTurn;
        dailyUsed: number;
        dailyLimit: number;
      }>(`/api/coach/sessions/${activeSession.id}/turns`, {
        method: "POST",
        body: JSON.stringify({ text: input.trim(), wasVoiceInput: usedVoice, elapsedSeconds: sessionSeconds }),
      });
      setActiveSession(res.session);
      setTurns((prev) => [...prev, res.userTurn, res.coachTurn]);
      setStatus((prev) => (prev ? { ...prev, dailyUsed: res.dailyUsed, dailyLimit: res.dailyLimit } : prev));
      setInput("");
      setUsedVoice(false);
      setDrillRunning(false);
      setDrillLeft(0);
      userMutedMicRef.current = false;
      if (autoVoiceRef.current && !res.coachTurn.isError) {
        setTimeout(() => speak(res.coachTurn.originalText, activeSession.language, true), 200);
      } else if (autoMicRef.current && !res.coachTurn.isError) {
        autoStartMicSoon();
      }
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to send response", "error");
    } finally {
      setSending(false);
    }
  };

  const completeSession = async () => {
    if (!activeSession) return;
    stopMicOnly();
    if (typeof window !== "undefined" && "speechSynthesis" in window) {
      window.speechSynthesis.cancel();
      setSpeakingText(null);
    }
    try {
      const updated = await apiFetch<CoachSession>(`/api/coach/sessions/${activeSession.id}/complete`, {
        method: "POST",
        body: JSON.stringify({ durationSeconds: sessionSeconds }),
      });
      setActiveSession(updated);
      showToast("Practice session completed! Progress saved.", "success");
      loadData();
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not complete session", "error");
    }
  };

  const deleteSession = async (id: string) => {
    try {
      await apiFetch(`/api/coach/sessions/${id}`, { method: "DELETE" });
      setDeleteId(null);
      showToast("Session deleted.", "success");
      loadData();
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Delete failed", "error");
    }
  };

  const latestCoachFeedback = [...turns].reverse().find((t) => t.role === "coach" && (t.hasCorrection || t.vocabularyTips.length > 0 || t.pronunciationTip || t.nextExercise));

  const formatDuration = (sec: number) => `${Math.floor(sec / 60)}m ${sec % 60}s`;

  return (
    <DashboardShell>
      {loading ? (
        <LoadingSkeleton rows={4} />
      ) : view === "session" && activeSession ? (
        <div className="space-y-4">
          {/* Session Top Bar */}
          <div className="surface-card rounded-2xl p-4 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-3">
              <button
                type="button"
                onClick={() => {
                  stopMicOnly();
                  if (typeof window !== "undefined" && "speechSynthesis" in window) {
                    window.speechSynthesis.cancel();
                    setSpeakingText(null);
                  }
                  viewRef.current = "home";
                  setView("home");
                  loadData();
                }}
                className="p-2 rounded-xl border border-[var(--border-color)] hover:bg-[var(--bg-elevated)] cursor-pointer"
              >
                <ArrowLeft className="w-4 h-4" />
              </button>
              <div>
                <h1 className="font-bold text-base">{activeSession.topic}</h1>
                <p className="text-xs text-[var(--text-secondary)]">
                  {MODES.find((m) => m.id === activeSession.mode)?.label} • {activeSession.level} • {formatDuration(sessionSeconds)}
                </p>
              </div>
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <button
                type="button"
                onClick={() => {
                  if (autoVoice && typeof window !== "undefined" && "speechSynthesis" in window) {
                    window.speechSynthesis.cancel();
                    setSpeakingText(null);
                  }
                  setAutoVoice((v) => !v);
                }}
                className={`inline-flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-semibold border cursor-pointer ${
                  autoVoice ? "border-[#06B6D4]/50 bg-[#06B6D4]/15 text-[#06B6D4]" : "bg-[var(--bg-elevated)] border-[var(--border-color)] text-[var(--text-secondary)]"
                }`}
              >
                {autoVoice ? <Volume2 className="w-3.5 h-3.5" /> : <VolumeX className="w-3.5 h-3.5" />}
                Auto Voice: {autoVoice ? "ON" : "OFF"}
              </button>
              <button
                type="button"
                onClick={() => {
                  setAutoMic((prev) => {
                    const next = !prev;
                    autoMicRef.current = next;
                    if (!next) {
                      userMutedMicRef.current = true;
                      stopMicOnly();
                    } else {
                      userMutedMicRef.current = false;
                    }
                    return next;
                  });
                }}
                className={`inline-flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-semibold border cursor-pointer ${
                  autoMic ? "border-[#10B981]/50 bg-[#10B981]/15 text-[#10B981]" : "bg-[var(--bg-elevated)] border-[var(--border-color)] text-[var(--text-secondary)]"
                }`}
                title="Automatically turn microphone ON after the AI Coach finishes speaking"
              >
                {autoMic ? <Mic className="w-3.5 h-3.5" /> : <MicOff className="w-3.5 h-3.5" />}
                Auto Mic: {autoMic ? "ON" : "OFF"}
              </button>
              {[30, 60, 120].map((sec) => (
                <button
                  key={sec}
                  type="button"
                  onClick={() => {
                    setDrillLeft(sec);
                    setDrillRunning(true);
                  }}
                  className="px-2.5 py-1.5 rounded-lg text-xs font-medium bg-[var(--bg-elevated)] border border-[var(--border-color)] hover:border-[#06B6D4] cursor-pointer"
                >
                  {sec === 30 ? "30s" : sec === 60 ? "1m" : "2m"} Timer
                </button>
              ))}
              {drillRunning && (
                <span className="px-2.5 py-1 rounded-lg bg-[#F59E0B]/15 text-[#F59E0B] text-xs font-mono font-bold">
                  {drillLeft}s left
                </span>
              )}
              {activeSession.status !== "Completed" && (
                <button
                  type="button"
                  onClick={completeSession}
                  className="px-3.5 py-1.5 rounded-xl bg-[#10B981] text-white text-xs font-semibold cursor-pointer"
                >
                  Finish Session
                </button>
              )}
            </div>
          </div>

          {activeSession.feedbackSummary && (
            <div className="p-4 rounded-2xl border border-[#10B981]/30 bg-[#10B981]/10 text-sm">
              <strong className="text-[#10B981]">Session Summary:</strong> {activeSession.feedbackSummary}
            </div>
          )}

          <div className="grid grid-cols-1 lg:grid-cols-12 gap-4">
            {/* Chat Column */}
            <div className="lg:col-span-7 surface-card rounded-2xl flex flex-col h-[62vh] min-h-[440px]">
              <div className="flex-1 overflow-y-auto p-4 space-y-3">
                {turns.map((t) => (
                  <div key={t.id} className={`flex ${t.role === "user" ? "justify-end" : "justify-start"}`}>
                    <div
                      className={`max-w-[88%] rounded-2xl px-4 py-3 text-sm leading-relaxed ${
                        t.role === "user"
                          ? "bg-gradient-to-r from-[#7C3AED] to-[#6D28D9] text-white"
                          : t.isError
                          ? "bg-amber-500/10 border border-amber-500/30"
                          : "bg-[var(--bg-elevated)] border border-[var(--border-color)]"
                      }`}
                    >
                      <p className="whitespace-pre-wrap">{t.originalText.replace(/\*\*/g, "")}</p>
                      <div className="flex items-center gap-3 mt-2 text-[10px] opacity-80">
                        <span>{t.wordCount} words</span>
                        {t.wasVoiceInput && <span>• Mic</span>}
                        {t.role === "coach" && (
                          <button
                            type="button"
                            onClick={() => speak(t.originalText, activeSession.language)}
                            className="inline-flex items-center gap-1 hover:opacity-100 cursor-pointer"
                          >
                            {speakingText === t.originalText ? <VolumeX className="w-3 h-3" /> : <Volume2 className="w-3 h-3" />}
                            {speakingText === t.originalText ? "Stop" : "Listen"}
                          </button>
                        )}
                      </div>
                    </div>
                  </div>
                ))}
                <div ref={bottomRef} />
              </div>

              {/* Input Box */}
              <div className="p-3 border-t border-[var(--border-color)] flex items-end gap-2">
                <button
                  type="button"
                  onClick={() => toggleMic(false)}
                  className={`p-2.5 rounded-xl border cursor-pointer shrink-0 ${
                    listening
                      ? "border-[#10B981] bg-[#10B981]/20 text-[#10B981]"
                      : "border-[var(--border-color)] bg-[var(--bg-primary)] text-[var(--text-secondary)] hover:text-[#7C3AED]"
                  }`}
                  title={listening ? "Stop recording" : "Speak via microphone"}
                >
                  {listening ? <MicOff className="w-4 h-4" /> : <Mic className="w-4 h-4" />}
                </button>
                <textarea
                  rows={2}
                  value={input}
                  onChange={(e) => setInput(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === "Enter" && !e.shiftKey) {
                      e.preventDefault();
                      sendTurn();
                    }
                  }}
                  placeholder={listening ? "Listening... speak clearly in English or Hindi" : "Speak using Mic or type your sentence here..."}
                  className="flex-1 resize-none px-3.5 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                />
                <button
                  type="button"
                  disabled={sending || !input.trim()}
                  onClick={sendTurn}
                  className="p-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white disabled:opacity-40 cursor-pointer shrink-0"
                >
                  <Send className="w-4 h-4" />
                </button>
              </div>
            </div>

            {/* Smart Feedback Panel */}
            <div className="lg:col-span-5 surface-card rounded-2xl p-5 space-y-4 h-[62vh] min-h-[440px] overflow-y-auto">
              <div className="flex items-center justify-between">
                <h2 className="font-bold text-sm flex items-center gap-2">
                  <Sparkles className="w-4 h-4 text-[#7C3AED]" /> Smart Feedback Panel
                </h2>
                {latestCoachFeedback?.grammarEstimate != null && (
                  <span className="px-2.5 py-0.5 rounded-full text-[11px] font-semibold bg-[#06B6D4]/15 text-[#06B6D4]">
                    AI Est: {latestCoachFeedback.grammarEstimate}%
                  </span>
                )}
              </div>

              {!latestCoachFeedback ? (
                <div className="text-xs text-[var(--text-secondary)] py-10 text-center">
                  Speak or type your first sentence to see instant grammar corrections, vocabulary tips, and practice examples.
                </div>
              ) : (
                <div className="space-y-3 text-xs">
                  {latestCoachFeedback.correctedText && (
                    <div className="p-3.5 rounded-xl bg-[#10B981]/10 border border-[#10B981]/25 space-y-1.5">
                      <div className="flex items-center justify-between">
                        <span className="font-bold text-[#10B981] uppercase text-[10px]">
                          {latestCoachFeedback.hasCorrection ? "Corrected English" : "Natural English"}
                        </span>
                        <button
                          type="button"
                          onClick={() => speak(latestCoachFeedback.correctedText!, "en")}
                          className="inline-flex items-center gap-1 text-[#10B981] font-semibold cursor-pointer"
                        >
                          <Volume2 className="w-3.5 h-3.5" /> Hear
                        </button>
                      </div>
                      <p className="text-sm font-medium text-[var(--text-primary)]">{latestCoachFeedback.correctedText}</p>
                    </div>
                  )}

                  {latestCoachFeedback.mistakeExplanation && (
                    <div className="p-3.5 rounded-xl bg-[var(--bg-elevated)] space-y-1">
                      <div className="font-bold text-[#F59E0B] uppercase text-[10px]">Simple Explanation</div>
                      <p className="text-[var(--text-secondary)] leading-relaxed">{latestCoachFeedback.mistakeExplanation}</p>
                    </div>
                  )}

                  {latestCoachFeedback.practiceExamples.length > 0 && (
                    <div className="p-3.5 rounded-xl bg-[var(--bg-elevated)] space-y-1.5">
                      <div className="font-bold text-[#06B6D4] uppercase text-[10px]">Practice Examples</div>
                      <ul className="space-y-1 list-disc pl-4 text-[var(--text-primary)]">
                        {latestCoachFeedback.practiceExamples.map((ex, i) => <li key={i}>{ex}</li>)}
                      </ul>
                    </div>
                  )}

                  {latestCoachFeedback.vocabularyTips.length > 0 && (
                    <div className="p-3.5 rounded-xl bg-[var(--bg-elevated)] space-y-1.5">
                      <div className="font-bold text-[#7C3AED] uppercase text-[10px]">Useful Vocabulary</div>
                      <ul className="space-y-1 text-[var(--text-secondary)]">
                        {latestCoachFeedback.vocabularyTips.map((v, i) => <li key={i}>• {v}</li>)}
                      </ul>
                    </div>
                  )}

                  {latestCoachFeedback.pronunciationTip && (
                    <div className="p-3.5 rounded-xl bg-[var(--bg-elevated)] space-y-1">
                      <div className="font-bold uppercase text-[10px] text-[var(--text-primary)]">
                        Pronunciation Tip <span className="font-normal text-[var(--text-secondary)]">(text guide — no audio score)</span>
                      </div>
                      <p className="text-[var(--text-secondary)]">{latestCoachFeedback.pronunciationTip}</p>
                    </div>
                  )}

                  {latestCoachFeedback.fluencyNote && (
                    <p className="text-[11px] text-[var(--text-secondary)] italic">{latestCoachFeedback.fluencyNote}</p>
                  )}

                  {latestCoachFeedback.nextExercise && (
                    <div className="p-3.5 rounded-xl bg-[#7C3AED]/10 border border-[#7C3AED]/25">
                      <div className="font-bold text-[#7C3AED] uppercase text-[10px] mb-1">Next 30s Exercise</div>
                      <p className="text-[var(--text-primary)]">{latestCoachFeedback.nextExercise}</p>
                    </div>
                  )}
                </div>
              )}
            </div>
          </div>
        </div>
      ) : view === "progress" && progress ? (
        <div className="space-y-6">
          <div className="flex items-center justify-between">
            <h1 className="text-2xl font-bold flex items-center gap-2">
              <BarChart3 className="w-6 h-6 text-[#7C3AED]" /> Speaking Progress &amp; History
            </h1>
            <button
              type="button"
              onClick={() => setView("home")}
              className="px-4 py-2 rounded-xl border border-[var(--border-color)] text-sm cursor-pointer"
            >
              Back to Coach
            </button>
          </div>

          <div className="grid grid-cols-2 md:grid-cols-4 gap-4">
            {[
              { label: "Completed Sessions", val: progress.completedSessions },
              { label: "Speaking Time", val: formatDuration(progress.totalSpeakingSeconds) },
              { label: "Words Practiced", val: progress.totalWordsSpoken },
              { label: "Avg Grammar (AI Est)", val: `${progress.avgGrammarEstimate}%` },
            ].map((k) => (
              <div key={k.label} className="surface-card rounded-2xl p-4">
                <div className="text-xs text-[var(--text-secondary)]">{k.label}</div>
                <div className="text-2xl font-bold mt-1">{k.val}</div>
              </div>
            ))}
          </div>

          <div className="surface-card rounded-2xl p-6 space-y-3">
            <h2 className="font-bold text-base">Practice History ({progress.recentSessions.length})</h2>
            {progress.recentSessions.length === 0 ? (
              <p className="text-sm text-[var(--text-secondary)]">No practice sessions yet. Start your first speaking drill!</p>
            ) : (
              <div className="space-y-2">
                {progress.recentSessions.map((s) => (
                  <div key={s.id} className="p-3.5 rounded-xl bg-[var(--bg-elevated)] flex flex-wrap items-center justify-between gap-3 text-sm">
                    <div>
                      <div className="font-semibold">{s.topic}</div>
                      <div className="text-xs text-[var(--text-secondary)]">
                        {MODES.find((m) => m.id === s.mode)?.label} • {s.level} • {s.turnsCount} turns • {formatDuration(s.durationSeconds)} • {s.status}
                      </div>
                    </div>
                    <div className="flex items-center gap-2">
                      <button
                        type="button"
                        onClick={() => openSession(s.id)}
                        className="px-3 py-1.5 rounded-lg border border-[var(--border-color)] text-xs font-medium cursor-pointer"
                      >
                        Open
                      </button>
                      <button
                        type="button"
                        onClick={() => setDeleteId(s.id)}
                        className="p-1.5 rounded-lg text-red-400 hover:bg-red-500/10 cursor-pointer"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      ) : (
        /* HOME / SETUP VIEW */
        <div className="space-y-6">
          <div className="surface-card rounded-3xl p-6 sm:p-8 flex flex-col lg:flex-row lg:items-center justify-between gap-6 border-[#7C3AED]/25">
            <div className="space-y-2 max-w-2xl">
              <div className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-[#10B981]/15 text-[#10B981] text-xs font-semibold">
                <CheckCircle2 className="w-3.5 h-3.5" /> 100% Free Personal English Coach
              </div>
              <h1 className="text-2xl sm:text-3xl font-bold">QYNTRA AI Communication Coach</h1>
              <p className="text-sm text-[var(--text-secondary)]">
                Select Level → Choose Topic → Speak with AI → Get Corrections → Practice Again → Track Improvement.
              </p>
            </div>
            <div className="flex flex-wrap gap-2.5">
              <button
                type="button"
                onClick={() => setView("progress")}
                className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl border border-[var(--border-color)] text-sm font-medium hover:bg-[var(--bg-elevated)] cursor-pointer"
              >
                <BarChart3 className="w-4 h-4 text-[#06B6D4]" /> My Progress
              </button>
              <button
                type="button"
                disabled={sending}
                onClick={() => startPractice()}
                className="inline-flex items-center gap-2 px-5 py-2.5 rounded-xl bg-gradient-to-r from-[#7C3AED] to-[#06B6D4] text-white text-sm font-semibold shadow-md cursor-pointer"
              >
                <Play className="w-4 h-4" /> Start Practicing
              </button>
            </div>
          </div>

          {status && !status.aiConfigured && (
            <div className="p-3.5 rounded-xl border border-amber-500/30 bg-amber-500/10 text-xs text-amber-400 flex items-start gap-2">
              <AlertTriangle className="w-4 h-4 shrink-0 mt-0.5" />
              <span>{status.configNotice}</span>
            </div>
          )}

          {/* Level & Language Selector */}
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div className="surface-card rounded-2xl p-5 space-y-3">
              <div className="text-xs font-bold uppercase tracking-wider text-[var(--text-secondary)]">1. Learning Level</div>
              <div className="grid grid-cols-3 gap-2">
                {(["beginner", "intermediate", "advanced"] as CoachLevel[]).map((lv) => (
                  <button
                    key={lv}
                    type="button"
                    onClick={() => setLevel(lv)}
                    className={`px-3 py-2 rounded-xl text-xs font-semibold capitalize border cursor-pointer ${
                      level === lv
                        ? "bg-[#7C3AED] text-white border-[#7C3AED]"
                        : "bg-[var(--bg-primary)] border-[var(--border-color)] text-[var(--text-secondary)]"
                    }`}
                  >
                    {lv}
                  </button>
                ))}
              </div>
            </div>

            <div className="surface-card rounded-2xl p-5 space-y-3">
              <div className="text-xs font-bold uppercase tracking-wider text-[var(--text-secondary)] flex items-center gap-1.5">
                <Languages className="w-3.5 h-3.5 text-[#06B6D4]" /> 2. Coaching Language
              </div>
              <div className="grid grid-cols-3 gap-2">
                {[
                  { id: "hinglish" as CoachLang, label: "Hinglish" },
                  { id: "hi" as CoachLang, label: "हिन्दी" },
                  { id: "en" as CoachLang, label: "English" },
                ].map((lg) => (
                  <button
                    key={lg.id}
                    type="button"
                    onClick={() => setLanguage(lg.id)}
                    className={`px-3 py-2 rounded-xl text-xs font-semibold border cursor-pointer ${
                      language === lg.id
                        ? "bg-[#06B6D4] text-white border-[#06B6D4]"
                        : "bg-[var(--bg-primary)] border-[var(--border-color)] text-[var(--text-secondary)]"
                    }`}
                  >
                    {lg.label}
                  </button>
                ))}
              </div>
            </div>
          </div>

          {/* 7 Practice Modes Grid */}
          <div className="space-y-3">
            <h2 className="text-lg font-bold">3. Choose Practice Mode &amp; Topic</h2>
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
              {MODES.map((m) => {
                const active = selectedMode === m.id;
                return (
                  <button
                    key={m.id}
                    type="button"
                    onClick={() => {
                      setSelectedMode(m.id);
                      setSelectedTopic(m.topics[0]);
                    }}
                    className={`surface-card rounded-2xl p-4 text-left space-y-2 transition-all cursor-pointer ${
                      active ? "border-[#7C3AED] bg-[#7C3AED]/10" : "hover:border-[#06B6D4]/50"
                    }`}
                  >
                    <div className={`w-9 h-9 rounded-xl flex items-center justify-center ${active ? "bg-[#7C3AED] text-white" : "bg-[var(--bg-elevated)] text-[#06B6D4]"}`}>
                      <m.icon className="w-4 h-4" />
                    </div>
                    <div className="font-semibold text-sm">{m.label}</div>
                    <div className="text-xs text-[var(--text-secondary)]">{m.desc}</div>
                  </button>
                );
              })}
            </div>
          </div>

          {/* Topic Chips + Optional Skills/Resume */}
          <div className="surface-card rounded-2xl p-5 space-y-4">
            <div className="flex flex-wrap items-center justify-between gap-4">
              <div className="space-y-2">
                <div className="text-xs font-bold uppercase tracking-wider text-[var(--text-secondary)]">
                  Starter Topics for {currentModeObj.label}
                </div>
                <div className="flex flex-wrap gap-2">
                  {currentModeObj.topics.map((t) => (
                    <button
                      key={t}
                      type="button"
                      onClick={() => setSelectedTopic(t)}
                      className={`px-3 py-1.5 rounded-full text-xs font-medium border cursor-pointer ${
                        selectedTopic === t
                          ? "bg-[#7C3AED]/15 border-[#7C3AED] text-[#7C3AED] dark:text-[#22D3EE]"
                          : "bg-[var(--bg-primary)] border-[var(--border-color)] text-[var(--text-secondary)]"
                      }`}
                    >
                      {t}
                    </button>
                  ))}
                </div>
              </div>
              <button
                type="button"
                disabled={sending}
                onClick={() => startPractice()}
                className="px-6 py-3 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] text-white text-sm font-semibold cursor-pointer shrink-0"
              >
                Start: {selectedTopic}
              </button>
            </div>
            <div>
              <label className="block text-xs font-medium text-[var(--text-secondary)] mb-1">
                Your Skills / Resume Focus (Optional — Coach asks personalized English questions!)
              </label>
              <input
                value={targetSkills}
                onChange={(e) => setTargetSkills(e.target.value)}
                placeholder="e.g. Web Development, React, ASP.NET Core, SQL, Data Analytics, Python, My internship project..."
                className="w-full px-3.5 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
              />
            </div>
          </div>

          {/* Mini Stats Bar */}
          {progress && (
            <div className="grid grid-cols-2 md:grid-cols-4 gap-3">
              {[
                { label: "Speaking Streak", val: `${progress.speakingStreak} days`, icon: Sparkles },
                { label: "Sessions Done", val: progress.completedSessions, icon: CheckCircle2 },
                { label: "Speaking Time", val: formatDuration(progress.totalSpeakingSeconds), icon: Clock },
                { label: "Free Turns Today", val: `${progress.dailyUsed}/${progress.dailyLimit}`, icon: MessageCircleHeart },
              ].map((s) => (
                <div key={s.label} className="surface-card rounded-2xl p-4 flex items-center gap-3">
                  <s.icon className="w-5 h-5 text-[#06B6D4] shrink-0" />
                  <div>
                    <div className="text-[11px] text-[var(--text-secondary)]">{s.label}</div>
                    <div className="font-bold text-sm">{s.val}</div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      <ConfirmDialog
        open={Boolean(deleteId)}
        title="Delete Practice Session"
        message="Delete this communication practice session permanently?"
        confirmLabel="Delete"
        onCancel={() => setDeleteId(null)}
        onConfirm={() => deleteId && deleteSession(deleteId)}
      />
    </DashboardShell>
  );
}
