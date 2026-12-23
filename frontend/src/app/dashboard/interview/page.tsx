"use client";

import React, { useEffect, useMemo, useRef, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { ConfirmDialog } from "@/components/UIHelpers";
import { apiDownload, apiFetch } from "@/lib/api";
import { useAuth, useToast } from "@/context/Providers";
import {
  ArrowLeft,
  ArrowRight,
  Briefcase,
  CheckCircle2,
  Download,
  FileText,
  Mic,
  MicOff,
  PhoneOff,
  Search,
  Sparkles,
  Upload,
  User as UserIcon,
  Video,
  VideoOff,
  Volume2,
  VolumeX,
} from "lucide-react";

interface InterviewRole {
  id: string;
  categoryId: string;
  categoryName: string;
  name: string;
  slug: string;
  defaultSkillsCsv: string;
  isPopular: boolean;
}

interface InterviewCategory {
  id: string;
  name: string;
  slug: string;
  description: string;
  roles: InterviewRole[];
}

interface InterviewQuestion {
  id: string;
  questionText: string;
  topicTag: string;
  orderIndex: number;
  answer?: {
    userAnswerText: string;
    scoreOutOf10: number;
    technicalScore: number;
    communicationScore: number;
    overallScore: number;
    technicalFeedback: string;
    communicationFeedback: string;
    missingPoints: string[];
    mistakes: string[];
    suggestions: string[];
    suggestedImprovedAnswer: string;
  };
}

interface InterviewSession {
  id: string;
  category: string;
  jobRole: string;
  interviewType: string;
  experienceLevel: string;
  difficulty: string;
  status: string;
  overallScore: number;
  feedbackSummary?: string;
  strengths: string[];
  weaknesses: string[];
  recommendations: string[];
  questions: InterviewQuestion[];
}

const SAMPLE_RESUME = `Rohan Sharma — Full Stack Software Engineer
Skills: C#, ASP.NET Core 10, Entity Framework Core, SQL Server, React.js, Next.js, TypeScript, JWT Authentication, Tailwind CSS, Git.
Experience & Projects:
1. QYNTRA AI Learning Platform: Built a layered ASP.NET Core Web API with SQL Server, JWT refresh-token rotation, and Next.js App Router frontend.
2. E-Commerce Order Service: Designed RESTful APIs with EF Core, optimized SQL Server indexes, and reduced query latency by 40%.`;

type SpeechRecognitionInstance = {
  continuous: boolean;
  interimResults: boolean;
  lang: string;
  onresult: ((event: { resultIndex: number; results: ArrayLike<{ isFinal: boolean; 0: { transcript: string } }> }) => void) | null;
  onerror: ((event: { error: string }) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
};

export default function InterviewPage() {
  const { user } = useAuth();
  const { showToast } = useToast();

  // Dynamic Catalog State
  const [catalog, setCatalog] = useState<InterviewCategory[]>([]);
  const [catalogLoading, setCatalogLoading] = useState(true);
  const [roleSearch, setRoleSearch] = useState("");
  const [activeCatFilter, setActiveCatFilter] = useState("All");
  const [selectedCategory, setSelectedCategory] = useState("Software Development & Programming");
  const [selectedRole, setSelectedRole] = useState("Full Stack Developer");
  const [specificSkills, setSpecificSkills] = useState("Frontend, Backend, Databases, REST APIs, Auth");

  // Interview Config
  const [difficulty, setDifficulty] = useState("Intermediate");
  const [interviewType, setInterviewType] = useState("Mixed");
  const [questionCount, setQuestionCount] = useState(5);
  const [experienceLevel, setExperienceLevel] = useState("0-1 Years");
  const [jobDescription, setJobDescription] = useState("");
  const [resumeText, setResumeText] = useState("");

  // Session State
  const [sessions, setSessions] = useState<InterviewSession[]>([]);
  const [active, setActive] = useState<InterviewSession | null>(null);
  const [answerText, setAnswerText] = useState("");
  const [interimText, setInterimText] = useState("");
  const [activeQIndex, setActiveQIndex] = useState(0);
  const [loading, setLoading] = useState(false);
  const [confirmEnd, setConfirmEnd] = useState(false);

  // Voice & Video Call States
  const [voiceEnabled, setVoiceEnabled] = useState(true);
  const [isSpeaking, setIsSpeaking] = useState(false);
  const [isListening, setIsListening] = useState(false);
  const [aiMood, setAiMood] = useState<"idle" | "welcoming" | "speaking" | "listening" | "thinking" | "impressed" | "encouraging" | "coaching">("idle");
  const [reactionCue, setReactionCue] = useState<string>("");
  const moodResetRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const [micLevel, setMicLevel] = useState(0);
  const [micError, setMicError] = useState<string | null>(null);
  const [speechSupported, setSpeechSupported] = useState(false);
  const [cameraOn, setCameraOn] = useState(false);
  const [faceStatus, setFaceStatus] = useState<"off" | "checking" | "verified" | "not_visible">("off");
  const [callSeconds, setCallSeconds] = useState(0);
  const [interviewerLog, setInterviewerLog] = useState<{ role: "ai" | "system"; text: string; time: string }[]>([]);
  const lastActivityRef = useRef<number>(0);
  const silenceNudgedRef = useRef<boolean>(false);
  const faceWarnedRef = useRef<boolean>(false);
  const isListeningRef = useRef<boolean>(false);
  const userMutedMicRef = useRef<boolean>(false);
  const activeRef = useRef<InterviewSession | null>(null);
  const voiceRef = useRef<SpeechSynthesisVoice | null>(null);
  const [voiceLabel, setVoiceLabel] = useState<string>("en-IN");
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const streamRef = useRef<MediaStream | null>(null);
  const micStreamRef = useRef<MediaStream | null>(null);
  const audioCtxRef = useRef<AudioContext | null>(null);
  const micAnimRef = useRef<number | null>(null);
  const recognitionRef = useRef<SpeechRecognitionInstance | null>(null);

  const loadCatalog = () => {
    setCatalogLoading(true);
    apiFetch<InterviewCategory[]>("/api/interviews/categories")
      .then((cats) => setCatalog(cats))
      .catch(() => {
        setTimeout(() => {
          apiFetch<InterviewCategory[]>("/api/interviews/categories")
            .then(setCatalog)
            .catch(() => showToast("Could not load interview roles. Please check backend server.", "error"));
        }, 1200);
      })
      .finally(() => setCatalogLoading(false));
  };

  useEffect(() => {
    lastActivityRef.current = Date.now();
    loadCatalog();
    apiFetch<InterviewSession[]>("/api/interviews").then(setSessions).catch(() => {});

    const w = window as unknown as {
      SpeechRecognition?: new () => SpeechRecognitionInstance;
      webkitSpeechRecognition?: new () => SpeechRecognitionInstance;
    };
    setSpeechSupported(Boolean(w.SpeechRecognition || w.webkitSpeechRecognition));

    // Preload and LOCK one consistent natural Indian English (en-IN) voice so it never changes mid-interview
    const loadPreferredVoice = () => {
      if (typeof window === "undefined" || !("speechSynthesis" in window)) return;
      const voices = window.speechSynthesis.getVoices();
      if (!voices.length) return;
      const isFemaleVoice = (name: string) =>
        /neerja|heera|veena|swara|aria|jenny|zira|samantha|susan|hazel|sonia|libby|natasha|female|karen|moira|tessa|victoria|fiona|serena|aditi|kavya|ananya|isha|linda|catherine/i.test(name);
      const isMaleIndian = (v: SpeechSynthesisVoice) =>
        v.lang.toLowerCase().startsWith("en-in") &&
        /prabhat|ravi|rishi|madhur|arjun|dev|kabir|hemant|male/i.test(v.name) &&
        !isFemaleVoice(v.name);
      const isMaleEnglish = (v: SpeechSynthesisVoice) =>
        v.lang.toLowerCase().startsWith("en") &&
        /male|prabhat|ravi|rishi|madhur|david|mark|guy|andrew|brian|eric|daniel|george|oliver|ryan|alex|fred|aaron|thomas|james|william|chris|matthew|richard/i.test(v.name) &&
        !isFemaleVoice(v.name);

      // Lock strictly to a natural MALE voice (Indian English male first!)
      if (voiceRef.current && isMaleIndian(voiceRef.current)) return;

      const preferred =
        voices.find(isMaleIndian) ||
        voices.find((v) => v.lang.toLowerCase().startsWith("en-in") && !isFemaleVoice(v.name)) ||
        voices.find((v) => v.lang.toLowerCase().startsWith("en-gb") && isMaleEnglish(v)) ||
        voices.find(isMaleEnglish) ||
        voices.find((v) => v.lang.toLowerCase().startsWith("en") && !isFemaleVoice(v.name)) ||
        voices.find((v) => v.lang.toLowerCase().startsWith("en-in")) ||
        voices.find((v) => v.lang.toLowerCase().startsWith("en"));

      if (preferred) {
        voiceRef.current = preferred;
        const isIn = preferred.lang.toLowerCase().includes("in");
        setVoiceLabel(isIn ? "Indian Male" : "Male EN");
      }
    };
    loadPreferredVoice();
    if (typeof window !== "undefined" && "speechSynthesis" in window) {
      window.speechSynthesis.addEventListener("voiceschanged", loadPreferredVoice);
    }

    return () => {
      if (typeof window !== "undefined" && "speechSynthesis" in window) {
        window.speechSynthesis.removeEventListener("voiceschanged", loadPreferredVoice);
      }
      stopAllMedia();
    };
  }, []);

  useEffect(() => {
    activeRef.current = active;
    if (!active) {
      setCallSeconds(0);
      return;
    }
    const timer = setInterval(() => setCallSeconds((s) => s + 1), 1000);
    return () => clearInterval(timer);
  }, [active]);

  // Attach camera stream cleanly whenever video element mounts
  useEffect(() => {
    if (cameraOn && streamRef.current && videoRef.current) {
      videoRef.current.srcObject = streamRef.current;
      videoRef.current.play().catch(() => {});
    }
  }, [cameraOn, active]);

  // Real-time Face / Camera Visibility Check (runs immediately at 700ms, then every 2.5s)
  useEffect(() => {
    if (!active) {
      setFaceStatus("off");
      return;
    }
    if (!cameraOn && !streamRef.current) {
      setFaceStatus("off");
      const warnTimer = setTimeout(() => {
        if (!streamRef.current && !faceWarnedRef.current) {
          faceWarnedRef.current = true;
          const msg = "Please turn on your camera so I can verify your presence during this video interview.";
          pushLog("system", msg);
          // Log without interrupting Arjun Kapoor if he is currently speaking a question
          if (typeof window !== "undefined" && "speechSynthesis" in window && !window.speechSynthesis.speaking) {
            speakText(msg);
          }
        }
      }, 8000);
      return () => clearTimeout(warnTimer);
    }

    faceWarnedRef.current = false;
    setFaceStatus("checking");

    const runFaceCheck = async () => {
      const video = videoRef.current;
      const canvas = canvasRef.current;
      if (!video || !canvas || video.readyState < 2 || video.videoWidth === 0) return;

      const ctx = canvas.getContext("2d", { willReadFrequently: true });
      if (!ctx) return;
      canvas.width = 160;
      canvas.height = 120;
      ctx.drawImage(video, 0, 0, 160, 120);

      let faceDetected = false;
      const w = window as unknown as { FaceDetector?: new () => { detect: (img: HTMLCanvasElement) => Promise<unknown[]> } };
      if (w.FaceDetector) {
        try {
          const detector = new w.FaceDetector();
          const faces = await detector.detect(canvas);
          faceDetected = faces.length > 0;
        } catch {
          faceDetected = false;
        }
      }

      // Always fall through to reliable pixel luminance + contrast + skin-tone check if FaceDetector unavailable or returned 0
      if (!faceDetected) {
        const data = ctx.getImageData(35, 15, 90, 90).data;
        let sum = 0;
        let sumSq = 0;
        let skinPixels = 0;
        const n = data.length / 4;
        for (let i = 0; i < data.length; i += 4) {
          const r = data[i];
          const g = data[i + 1];
          const b = data[i + 2];
          const lum = 0.299 * r + 0.587 * g + 0.114 * b;
          sum += lum;
          sumSq += lum * lum;
          // Broad skin-tone / warm face-region heuristic across lighting conditions
          if (r > 55 && g > 35 && b > 20 && r > g && r > b && Math.abs(r - g) > 10) {
            skinPixels++;
          }
        }
        const mean = sum / n;
        const variance = sumSq / n - mean * mean;
        const skinRatio = skinPixels / n;
        faceDetected = mean > 20 && variance > 65 && (skinRatio > 0.04 || variance > 350);
      }

      if (faceDetected) {
        setFaceStatus("verified");
        faceWarnedRef.current = false;
      } else {
        setFaceStatus("not_visible");
        if (!faceWarnedRef.current) {
          faceWarnedRef.current = true;
          const warn = "I'm having trouble seeing your face clearly. Please adjust your lighting or sit in front of the camera.";
          pushLog("system", warn);
          if (typeof window !== "undefined" && "speechSynthesis" in window && !window.speechSynthesis.speaking) {
            speakText(warn);
          }
        }
      }
    };

    const initialTimer = setTimeout(runFaceCheck, 700);
    const checkInterval = setInterval(runFaceCheck, 2500);

    return () => {
      clearTimeout(initialTimer);
      clearInterval(checkInterval);
    };
  }, [active, cameraOn]);

  // Sync AI interviewer human reaction state with speaking / grading states
  useEffect(() => {
    if (isSpeaking) {
      setAiMood("speaking");
    } else if (loading) {
      setAiMood("thinking");
      setReactionCue("Reviewing your answer & taking notes...");
    }
  }, [isSpeaking, loading]);

  // Natural human micro-reactions while candidate is speaking
  useEffect(() => {
    if (!active || !isListening || isSpeaking || loading) return;
    const cues = [
      "Nods attentively...",
      "Hmm, go on — I'm listening",
      "Taking quick notes...",
      "Following your point",
      "Good, keep explaining!",
    ];
    let idx = 0;
    setAiMood("listening");
    setReactionCue(cues[0]);
    const t = setInterval(() => {
      idx = (idx + 1) % cues.length;
      setReactionCue(cues[idx]);
    }, 3500);
    return () => clearInterval(t);
  }, [active, isListening, isSpeaking, loading]);

  useEffect(() => {
    return () => {
      if (moodResetRef.current) clearTimeout(moodResetRef.current);
    };
  }, []);

  useEffect(() => {
    if (!active) return;
    const q = active.questions[activeQIndex];
    if (!q || q.answer) return;

    const nudgeTimer = setInterval(() => {
      if (isSpeaking || isListening || loading) return;
      const idleMs = Date.now() - lastActivityRef.current;
      if (idleMs >= 16000 && !silenceNudgedRef.current && !answerText.trim()) {
        silenceNudgedRef.current = true;
        const nudge = "Are you there? Take your time—whenever you're ready, click 'Speak Answer' or type your thoughts so we can discuss it.";
        pushLog("ai", nudge);
        speakText(nudge);
      }
    }, 3000);

    return () => clearInterval(nudgeTimer);
  }, [active, activeQIndex, isSpeaking, isListening, loading, answerText]);

  const popularRoles = useMemo(
    () => catalog.flatMap((c) => c.roles).filter((r) => r.isPopular).slice(0, 12),
    [catalog]
  );

  const filteredCategories = useMemo(() => {
    const q = roleSearch.trim().toLowerCase();
    const tokens = q.split(/\s+/).filter(Boolean).map((t) => (t.length >= 5 ? t.slice(0, 4) : t));

    return catalog
      .filter((c) => activeCatFilter === "All" || c.name === activeCatFilter)
      .map((c) => ({
        ...c,
        roles: tokens.length
          ? c.roles.filter((r) => {
              const haystack = `${r.name} ${r.defaultSkillsCsv} ${c.name}`.toLowerCase();
              return tokens.every((tok) => haystack.includes(tok));
            })
          : c.roles,
      }))
      .filter((c) => c.roles.length > 0);
  }, [catalog, roleSearch, activeCatFilter]);

  const selectRole = (role: InterviewRole) => {
    setSelectedCategory(role.categoryName);
    setSelectedRole(role.name);
    setSpecificSkills(role.defaultSkillsCsv);
    showToast(`Selected role: ${role.name}`, "info");
  };

  const pushLog = (role: "ai" | "system", text: string) => {
    const time = new Date().toLocaleTimeString([], { hour: "2-digit", minute: "2-digit", second: "2-digit" });
    setInterviewerLog((prev) => [...prev.slice(-8), { role, text, time }]);
  };

  const releaseMicMeter = () => {
    if (micAnimRef.current) cancelAnimationFrame(micAnimRef.current);
    micAnimRef.current = null;
    micStreamRef.current?.getTracks().forEach((t) => t.stop());
    micStreamRef.current = null;
    if (audioCtxRef.current && audioCtxRef.current.state !== "closed") {
      audioCtxRef.current.close().catch(() => {});
    }
    audioCtxRef.current = null;
    setMicLevel(0);
  };

  const stopMicResources = () => {
    isListeningRef.current = false;
    const rec = recognitionRef.current;
    recognitionRef.current = null;
    try { rec?.stop(); } catch { }
    releaseMicMeter();
    setIsListening(false);
    setInterimText("");
  };

  const stopAllMedia = () => {
    if (typeof window !== "undefined" && "speechSynthesis" in window) {
      window.speechSynthesis.cancel();
    }
    stopMicResources();
    streamRef.current?.getTracks().forEach((t) => t.stop());
    streamRef.current = null;
    setCameraOn(false);
    setIsSpeaking(false);
  };

  const toggleCamera = async () => {
    if (cameraOn) {
      streamRef.current?.getTracks().forEach((t) => t.stop());
      streamRef.current = null;
      if (videoRef.current) videoRef.current.srcObject = null;
      setCameraOn(false);
      return;
    }

    try {
      const stream = await navigator.mediaDevices.getUserMedia({ video: true, audio: false });
      streamRef.current = stream;
      setCameraOn(true);
    } catch (err) {
      const e = err as { name?: string; message?: string };
      if (e?.name === "NotAllowedError" || e?.name === "PermissionDeniedError") {
        showToast("Camera permission blocked in this browser. Open http://localhost:3000/dashboard/interview in Chrome/Edge and allow Camera.", "warning");
      } else if (e?.name === "NotFoundError") {
        showToast("No camera hardware detected on this device.", "warning");
      } else if (e?.name === "NotReadableError") {
        showToast("Camera is busy in another app. Close other camera apps and try again.", "warning");
      } else {
        showToast(`Camera unavailable (${e?.name || "Unknown"}).`, "warning");
      }
    }
  };

  const autoStartMicSoon = () => {
    setTimeout(() => {
      if (activeRef.current && !userMutedMicRef.current && !isListeningRef.current) {
        void toggleListening(true);
      }
    }, 350);
  };

  const speakText = (text: string, autoListenAfter = false) => {
    if (!voiceEnabled || typeof window === "undefined" || !("speechSynthesis" in window)) {
      if (autoListenAfter) autoStartMicSoon();
      return;
    }
    window.speechSynthesis.cancel();
    const utter = new SpeechSynthesisUtterance(text);
    const chosenVoice = voiceRef.current;
    if (chosenVoice) {
      utter.voice = chosenVoice;
      utter.lang = chosenVoice.lang || "en-IN";
    } else {
      utter.lang = "en-IN";
    }
    utter.rate = 0.95;
    utter.pitch = 0.9;
    utter.onstart = () => setIsSpeaking(true);
    utter.onend = () => {
      setIsSpeaking(false);
      if (autoListenAfter) autoStartMicSoon();
    };
    utter.onerror = () => {
      setIsSpeaking(false);
      if (autoListenAfter) autoStartMicSoon();
    };
    window.speechSynthesis.speak(utter);
  };

  const stopSpeaking = () => {
    if (typeof window !== "undefined" && "speechSynthesis" in window) {
      window.speechSynthesis.cancel();
    }
    setIsSpeaking(false);
  };

  const attachMicLevelMeter = async (requireMicStream: boolean): Promise<boolean> => {
    if (!navigator.mediaDevices?.getUserMedia) {
      if (requireMicStream) {
        const msg = "Microphone API unavailable. Open http://localhost:3000 (or HTTPS) in Chrome or Edge.";
        setMicError(msg);
        showToast(msg, "error");
      }
      return false;
    }

    try {
      const micStream = await navigator.mediaDevices.getUserMedia({ audio: true, video: false });
      // If user already stopped listening while awaiting permission, release immediately
      if (!isListeningRef.current && !requireMicStream) {
        micStream.getTracks().forEach((t) => t.stop());
        return false;
      }
      micStreamRef.current = micStream;
      const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (AudioCtx) {
        const ctx = new AudioCtx();
        audioCtxRef.current = ctx;
        if (ctx.state === "suspended") {
          await ctx.resume().catch(() => {});
        }
        const src = ctx.createMediaStreamSource(micStream);
        const analyser = ctx.createAnalyser();
        analyser.fftSize = 256;
        src.connect(analyser);
        const buf = new Uint8Array(analyser.frequencyBinCount);
        const updateMeter = () => {
          if (!micStreamRef.current) return;
          analyser.getByteFrequencyData(buf);
          const avg = buf.reduce((a, b) => a + b, 0) / buf.length;
          setMicLevel(Math.min(100, Math.round((avg / 90) * 100)));
          micAnimRef.current = requestAnimationFrame(updateMeter);
        };
        updateMeter();
      }
      return true;
    } catch (err) {
      if (!requireMicStream) return false;
      const e = err as { name?: string };
      let msg = `Microphone unavailable (${e?.name || "Error"}). Check Windows microphone privacy settings.`;
      if (e?.name === "NotAllowedError" || e?.name === "PermissionDeniedError") {
        msg = "Microphone permission is blocked. Click the lock/tune icon in your browser address bar, set Microphone to Allow, then try again.";
      } else if (e?.name === "NotFoundError") {
        msg = "No microphone device detected on this PC. Please connect a mic or headset.";
      } else if (e?.name === "NotReadableError") {
        msg = "Microphone is busy in another app (Zoom/Teams/OBS). Close it and try again.";
      }
      setMicError(msg);
      showToast(msg, "error");
      return false;
    }
  };

  const toggleListening = async (isAuto = false) => {
    if (isListening || isListeningRef.current) {
      if (!isAuto) {
        userMutedMicRef.current = true;
        stopMicResources();
      }
      return;
    }
    if (!isAuto) {
      userMutedMicRef.current = false;
    }

    stopSpeaking();
    setMicError(null);

    if (typeof window !== "undefined" && !window.isSecureContext) {
      const msg = "Microphone requires localhost or HTTPS. Open http://localhost:3000/dashboard/interview.";
      setMicError(msg);
      showToast(msg, "error");
      return;
    }

    const w = window as unknown as {
      SpeechRecognition?: new () => SpeechRecognitionInstance;
      webkitSpeechRecognition?: new () => SpeechRecognitionInstance;
    };
    const SpeechRec = w.SpeechRecognition || w.webkitSpeechRecognition;

    // 1. Prefer starting SpeechRecognition synchronously inside the click handler (fresh user gesture).
    // This prevents Windows Chrome/Edge exclusive-device audio-capture conflicts with getUserMedia.
    if (SpeechRec) {
      try {
        const rec = new SpeechRec();
        rec.continuous = true;
        rec.interimResults = true;
        rec.lang = "en-IN";
        let releasedConflictStream = false;

        isListeningRef.current = true;
        setIsListening(true);
        lastActivityRef.current = Date.now();
        recognitionRef.current = rec;

        rec.onresult = (event) => {
          lastActivityRef.current = Date.now();
          let finalChunk = "";
          let interimChunk = "";
          for (let i = event.resultIndex; i < event.results.length; i++) {
            const res = event.results[i];
            if (res.isFinal) finalChunk += res[0].transcript + " ";
            else interimChunk += res[0].transcript;
          }
          if (finalChunk) {
            setAnswerText((prev) => (prev ? `${prev.trimEnd()} ${finalChunk.trim()}` : finalChunk.trim()));
          }
          setInterimText(interimChunk);
        };

        rec.onerror = (ev) => {
          if (ev.error === "no-speech" || ev.error === "aborted") {
            return;
          }
          if (ev.error === "audio-capture" && micStreamRef.current && !releasedConflictStream) {
            releasedConflictStream = true;
            releaseMicMeter();
            setTimeout(() => {
              if (isListeningRef.current && recognitionRef.current === rec) {
                try { rec.start(); } catch { }
              }
            }, 150);
            return;
          }
          let msg = `Microphone error: ${ev.error}`;
          if (ev.error === "not-allowed" || ev.error === "service-not-allowed") {
            msg = "Microphone permission blocked. Click the lock/tune icon in your browser address bar, set Microphone to Allow, then click Speak Answer again.";
          } else if (ev.error === "audio-capture") {
            msg = "Could not capture audio from your microphone. Check Windows Sound Input & close any app using the mic.";
          } else if (ev.error === "network") {
            msg = "Speech-to-text network error. Check your internet connection or type your answer below.";
          }
          setMicError(msg);
          stopMicResources();
          showToast(msg, "error");
        };

        rec.onend = () => {
          if (isListeningRef.current && recognitionRef.current === rec) {
            setTimeout(() => {
              if (isListeningRef.current && recognitionRef.current === rec) {
                try { rec.start(); } catch { }
              }
            }, 120);
          }
        };

        rec.start();

        // Start optional audio level meter in the background without blocking or killing SpeechRecognition
        setTimeout(() => {
          if (isListeningRef.current) {
            void attachMicLevelMeter(false);
          }
        }, 350);
        return;
      } catch {
        stopMicResources();
      }
    }

    // 2. Fallback for browsers without SpeechRecognition (e.g. Firefox): turn on system mic + live meter
    isListeningRef.current = true;
    const ok = await attachMicLevelMeter(true);
    if (!ok) {
      isListeningRef.current = false;
      setIsListening(false);
      return;
    }
    setIsListening(true);
    lastActivityRef.current = Date.now();
    showToast("System mic is ON. Live speech-to-text works best in Chrome/Edge — you can also type below.", "warning");
  };

  const handleResumeUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    const ext = file.name.toLowerCase().split(".").pop() || "";

    try {
      let extracted = "";

      if (ext === "txt" || ext === "md") {
        extracted = await file.text();
      } else if (ext === "pdf") {
        const buffer = await file.arrayBuffer();
        const bytes = new Uint8Array(buffer);
        const rawLatin = new TextDecoder("latin1").decode(bytes);
        // Extract literal text strings inside PDF BT..ET / (...) Tj or [...] TJ operators
        const parts: string[] = [];
        const literalRegex = /\(([^()\\]*(?:\\.[^()\\]*)*)\)\s*Tj/g;
        let m: RegExpExecArray | null;
        while ((m = literalRegex.exec(rawLatin)) !== null) {
          parts.push(m[1].replace(/\\([nrt()\\])/g, "$1"));
        }
        const tjArrayRegex = /\[((?:[^\[\]]|\n)*?)\]\s*TJ/g;
        while ((m = tjArrayRegex.exec(rawLatin)) !== null) {
          const inner = m[1].match(/\(([^()\\]*(?:\\.[^()\\]*)*)\)/g);
          if (inner) {
            parts.push(inner.map((s) => s.slice(1, -1).replace(/\\([nrt()\\])/g, "$1")).join(""));
          }
        }
        extracted = parts.join(" ").replace(/\s+/g, " ").trim();
        // Fallback: readable ASCII runs if PDF used compressed/simple text objects
        if (extracted.length < 40) {
          const runs = rawLatin.match(/[A-Za-z0-9@._,+\-:/() ]{6,}/g) || [];
          const filtered = runs.filter((r) => !/obj|endobj|stream|endstream|FlateDecode|FontDescriptor|MediaBox|xref|trailer/i.test(r));
          extracted = filtered.join(" ").replace(/\s+/g, " ").trim();
        }
      } else if (ext === "docx") {
        const buffer = await file.arrayBuffer();
        const raw = new TextDecoder("utf-8", { fatal: false }).decode(new Uint8Array(buffer));
        const xmlTexts = raw.match(/<w:t[^>]*>([^<]+)<\/w:t>/g) || [];
        extracted = xmlTexts.map((t) => t.replace(/<[^>]+>/g, "")).join(" ").replace(/\s+/g, " ").trim();
      } else {
        showToast("Unsupported format. Please upload PDF, DOCX, TXT, or MD resume.", "error");
        e.target.value = "";
        return;
      }

      if (extracted.length < 25) {
        showToast(
          `Uploaded "${file.name}", but this ${ext.toUpperCase()} looks compressed/scanned. Please copy & paste your resume text into the box below.`,
          "warning"
        );
      } else {
        setResumeText(extracted.slice(0, 4000));
        showToast(`Loaded resume: ${file.name} (${Math.min(extracted.length, 4000)} chars)`, "success");
      }
    } catch {
      showToast("Could not read this file. Please paste your resume text into the box below.", "error");
    } finally {
      e.target.value = "";
    }
  };

  const startInterview = async () => {
    setLoading(true);
    stopSpeaking();
    try {
      const s = await apiFetch<InterviewSession>("/api/interviews/start", {
        method: "POST",
        body: JSON.stringify({
          category: selectedCategory,
          jobRole: selectedRole,
          difficulty,
          interviewType,
          questionCount,
          experienceLevel,
          specificSkills: specificSkills.trim() || null,
          jobDescription: jobDescription.trim() || null,
          resumeText: resumeText.trim() || null,
        }),
      });
      setActive(s);
      setActiveQIndex(0);
      setAnswerText("");
      setInterviewerLog([]);
      lastActivityRef.current = Date.now();
      silenceNudgedRef.current = false;
      faceWarnedRef.current = false;
      userMutedMicRef.current = false;
      setSessions((prev) => [s, ...prev]);
      if (!cameraOn && typeof navigator.mediaDevices?.getUserMedia === "function") {
        toggleCamera();
      }
      if (s.questions[0]) {
        pushLog("ai", s.questions[0].questionText);
        speakText(s.questions[0].questionText, true);
      }
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to start interview", "error");
    } finally {
      setLoading(false);
    }
  };

  const selectQuestion = (index: number) => {
    setActiveQIndex(index);
    setAnswerText("");
    lastActivityRef.current = Date.now();
    silenceNudgedRef.current = false;
    userMutedMicRef.current = false;
    if (active?.questions[index] && !active.questions[index].answer) {
      pushLog("ai", active.questions[index].questionText);
      speakText(active.questions[index].questionText, true);
    }
  };

  const submitAnswer = async () => {
    if (!active || !answerText.trim()) return;
    if (isListening || isListeningRef.current) {
      stopMicResources();
    }
    const q = active.questions[activeQIndex];
    setLoading(true);
    try {
      const updated = await apiFetch<InterviewSession>("/api/interviews/answer", {
        method: "POST",
        body: JSON.stringify({ sessionId: active.id, questionId: q.id, answerText }),
      });
      setActive(updated);
      setAnswerText("");
      setInterimText("");
      const evaluated = updated.questions[activeQIndex]?.answer;
      if (evaluated) {
        const missingMsg = evaluated.missingPoints.length > 0
          ? ` Missing points: ${evaluated.missingPoints.join(", ")}.`
          : "";
        const mistakeMsg = evaluated.mistakes.length > 0
          ? ` What went wrong: ${evaluated.mistakes.join(", ")}.`
          : "";
        const isIntro = q.topicTag.toLowerCase().includes("introduction") || activeQIndex === 0;
        const score = evaluated.scoreOutOf10;

        // Live human facial/card reaction based on how well the candidate answered
        if (moodResetRef.current) clearTimeout(moodResetRef.current);
        if (score >= 8) {
          setAiMood("impressed");
          setReactionCue("Impressed! Strong, clear answer.");
        } else if (score >= 6) {
          setAiMood("encouraging");
          setReactionCue("Solid effort! You're on the right track.");
        } else {
          setAiMood("coaching");
          setReactionCue("No worries — let's refine this together.");
        }
        moodResetRef.current = setTimeout(() => {
          setAiMood("idle");
          setReactionCue("");
        }, 12000);

        const highOpeners = [
          "That was really impressive!",
          "Spot on—I really liked how clearly you explained that!",
          "Great answer! That shows strong understanding.",
        ];
        const midOpeners = [
          "Hmm, good effort—you're on the right track.",
          "Nice, that covers the core idea well.",
          "Good start! Let me add a couple of details to make it even stronger.",
        ];
        const lowOpeners = [
          "No worries, this is a tricky one—let's break it down together.",
          "Hmm, I see where you're coming from, let me share a clearer way to frame this.",
          "Thanks for trying! Let me walk you through the stronger approach.",
        ];
        const pick = (arr: string[]) => arr[Math.floor(Math.random() * arr.length)];

        const spokenFeedback = score < 6
          ? isIntro
            ? `Thank you for introducing yourself! I scored this ${score} out of 10. ${evaluated.technicalFeedback}${missingMsg} A strong intro usually flows like this: ${evaluated.suggestedImprovedAnswer}`
            : `${pick(lowOpeners)} I scored this ${score} out of 10. ${evaluated.technicalFeedback}${mistakeMsg}${missingMsg} Here is the right way to answer it: ${evaluated.suggestedImprovedAnswer}`
          : isIntro
            ? `Really nice introduction! I'd rate it ${score} out of 10. ${evaluated.technicalFeedback}${missingMsg} Ready for the next question whenever you are.`
            : `${pick(score >= 8 ? highOpeners : midOpeners)} I'd rate this ${score} out of 10. ${evaluated.technicalFeedback}${missingMsg} ${evaluated.communicationFeedback}`;
        pushLog("ai", spokenFeedback);
        speakText(spokenFeedback);
      }
      showToast(
        evaluated && evaluated.scoreOutOf10 < 6
          ? "Answer needs correction — AI explanation ready!"
          : "Answer evaluated by Gemini AI!",
        evaluated && evaluated.scoreOutOf10 < 6 ? "warning" : "success"
      );
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Evaluation failed", "error");
    } finally {
      setLoading(false);
    }
  };

  const answeredCount = active ? active.questions.filter((q) => Boolean(q.answer)).length : 0;

  return (
    <DashboardShell>
      <div className="space-y-6">
        {!active ? (
          <>
            {/* Hero Header */}
            <div className="surface-card rounded-2xl p-6 bg-gradient-to-r from-[#7C3AED]/15 via-transparent to-[#06B6D4]/10 flex flex-col md:flex-row md:items-center justify-between gap-4">
              <div>
                <span className="text-xs font-semibold uppercase tracking-wider text-[#06B6D4]">
                  Any Role. Any Skill. One AI Interview Platform.
                </span>
                <h1 className="text-2xl sm:text-3xl font-bold mt-1">Universal AI Video Interview</h1>
                <p className="text-sm text-[var(--text-secondary)] mt-1">
                  Search from 130+ IT & Non-IT job roles across 15 industries, or paste any Job Description & Resume for a tailored video-call interview.
                </p>
              </div>
              <div className="surface-card rounded-xl px-4 py-3 text-right shrink-0">
                <div className="text-xs text-[var(--text-secondary)]">Selected Role</div>
                <div className="font-bold text-[#06B6D4]">{selectedRole}</div>
                <div className="text-[11px] text-[var(--text-secondary)]">{selectedCategory}</div>
              </div>
            </div>

            {/* 1. Searchable Job Role & Category System */}
            <div className="surface-card rounded-2xl p-6 space-y-5">
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
                <h2 className="font-semibold text-base flex items-center gap-2">
                  <Briefcase className="w-4 h-4 text-[#7C3AED]" />
                  1. Search Your Job Role ({catalogLoading ? "Loading..." : `${catalog.reduce((acc, c) => acc + c.roles.length, 0)} Roles`})
                </h2>
                <div className="flex items-center gap-2 w-full sm:w-80">
                  <div className="relative flex-1">
                    <Search className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-2.5" />
                    <input
                      value={roleSearch}
                      onChange={(e) => setRoleSearch(e.target.value)}
                      placeholder="Type any role (e.g. data, py, react, hr)..."
                      className="w-full pl-9 pr-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                    />
                  </div>
                  {catalog.length === 0 && !catalogLoading && (
                    <button type="button" onClick={loadCatalog} className="px-3 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold shrink-0">
                      Retry
                    </button>
                  )}
                </div>
              </div>

              {/* Custom Role Quick Action */}
              {roleSearch.trim() && (
                <button
                  type="button"
                  onClick={() => {
                    setSelectedRole(roleSearch.trim());
                    setSelectedCategory("Custom Role");
                    showToast(`Using custom role: ${roleSearch.trim()}`, "info");
                  }}
                  className="text-xs px-3 py-1.5 rounded-lg bg-[#7C3AED]/15 text-[#7C3AED] border border-[#7C3AED]/30 font-medium"
                >
                  + Use Custom Job Role: “{roleSearch.trim()}”
                </button>
              )}

              {/* Popular Roles */}
              <div className="space-y-2">
                <div className="text-xs font-medium text-[var(--text-secondary)]">Popular Roles</div>
                <div className="flex flex-wrap gap-2">
                  {popularRoles.map((r) => (
                    <button
                      key={r.id}
                      type="button"
                      onClick={() => selectRole(r)}
                      className={`px-3 py-1.5 rounded-xl text-xs font-medium border transition-colors ${
                        selectedRole === r.name
                          ? "border-[#7C3AED] bg-[#7C3AED] text-white shadow-sm"
                          : "border-[var(--border-color)] hover:border-[#06B6D4]/50"
                      }`}
                    >
                      {r.name}
                    </button>
                  ))}
                </div>
              </div>

              {/* Category Filter Pills */}
              <div className="flex flex-wrap gap-1.5 pt-2 border-t border-[var(--border-color)]">
                <button
                  type="button"
                  onClick={() => setActiveCatFilter("All")}
                  className={`px-2.5 py-1 rounded-lg text-xs font-medium ${
                    activeCatFilter === "All" ? "bg-[#06B6D4]/20 text-[#06B6D4]" : "text-[var(--text-secondary)] hover:bg-[var(--bg-elevated)]"
                  }`}
                >
                  All Categories
                </button>
                {catalog.map((c) => (
                  <button
                    key={c.id}
                    type="button"
                    onClick={() => setActiveCatFilter(c.name)}
                    className={`px-2.5 py-1 rounded-lg text-xs font-medium ${
                      activeCatFilter === c.name ? "bg-[#06B6D4]/20 text-[#06B6D4]" : "text-[var(--text-secondary)] hover:bg-[var(--bg-elevated)]"
                    }`}
                  >
                    {c.name}
                  </button>
                ))}
              </div>

              {/* Grouped Role Grid */}
              <div className="max-h-64 overflow-y-auto pr-1 space-y-4">
                {filteredCategories.map((cat) => (
                  <div key={cat.id} className="space-y-2">
                    <div className="text-xs font-semibold text-[#06B6D4] uppercase tracking-wider">{cat.name}</div>
                    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-2">
                      {cat.roles.map((r) => (
                        <button
                          key={r.id}
                          type="button"
                          onClick={() => selectRole(r)}
                          className={`text-left p-2.5 rounded-xl border text-xs transition-colors ${
                            selectedRole === r.name
                              ? "border-[#7C3AED] bg-[#7C3AED]/15"
                              : "border-[var(--border-color)] bg-[var(--bg-primary)] hover:border-[#06B6D4]/40"
                          }`}
                        >
                          <div className="font-semibold text-[var(--text-primary)]">{r.name}</div>
                          <div className="text-[11px] text-[var(--text-secondary)] truncate">{r.defaultSkillsCsv}</div>
                        </button>
                      ))}
                    </div>
                  </div>
                ))}
              </div>
            </div>

            {/* 2. Interview Configuration + Dynamic JD + Resume */}
            <div className="surface-card rounded-2xl p-6 space-y-5">
              <h2 className="font-semibold text-base">2. Configure Interview, Job Description & Resume</h2>

              <div className="grid grid-cols-2 sm:grid-cols-4 gap-4">
                <div>
                  <label className="block text-xs font-medium mb-1">Difficulty Level</label>
                  <select value={difficulty} onChange={(e) => setDifficulty(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                    <option value="Beginner">Beginner</option>
                    <option value="Intermediate">Intermediate</option>
                    <option value="Advanced">Advanced</option>
                    <option value="Expert">Expert</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-medium mb-1">Interview Type</label>
                  <select value={interviewType} onChange={(e) => setInterviewType(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                    <option value="Mixed">Mixed Interview</option>
                    <option value="Technical">Technical Interview</option>
                    <option value="HR">HR Interview</option>
                    <option value="Practical">Practical / Hands-on</option>
                    <option value="Coding">Coding</option>
                    <option value="Behavioral">Behavioral</option>
                    <option value="Scenario-Based">Scenario-Based</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-medium mb-1">Number of Questions</label>
                  <select value={questionCount} onChange={(e) => setQuestionCount(Number(e.target.value))} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                    <option value={5}>5 Questions (Quick)</option>
                    <option value={10}>10 Questions</option>
                    <option value={15}>15 Questions</option>
                    <option value={20}>20 Questions</option>
                    <option value={30}>30 Questions</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-medium mb-1">Experience Level</label>
                  <select value={experienceLevel} onChange={(e) => setExperienceLevel(e.target.value)} className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm">
                    <option value="Fresher">Fresher</option>
                    <option value="0-1 Years">0–1 Years</option>
                    <option value="1-3 Years">1–3 Years</option>
                    <option value="3-5 Years">3–5 Years</option>
                    <option value="5-10 Years">5–10 Years</option>
                    <option value="10+ Years">10+ Years</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="block text-xs font-medium mb-1">Target Skills (auto-filled from role, editable)</label>
                <input
                  value={specificSkills}
                  onChange={(e) => setSpecificSkills(e.target.value)}
                  className="w-full px-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
                />
              </div>

              <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
                <div className="space-y-1.5">
                  <label className="text-xs font-medium flex items-center gap-1.5">
                    <Sparkles className="w-3.5 h-3.5 text-[#06B6D4]" />
                    Dynamic Job Description (Optional — AI extracts skills & role)
                  </label>
                  <textarea
                    rows={4}
                    value={jobDescription}
                    onChange={(e) => setJobDescription(e.target.value)}
                    placeholder="e.g. We are hiring a Data Analyst with Excel, SQL, Python and Power BI skills..."
                    className="w-full p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
                  />
                </div>

                <div className="space-y-1.5">
                  <div className="flex items-center justify-between gap-2">
                    <label className="text-xs font-medium flex items-center gap-1.5">
                      <FileText className="w-3.5 h-3.5 text-[#7C3AED]" />
                      Your Resume (Optional — AI asks from your projects)
                    </label>
                    <div className="flex gap-2">
                      <button type="button" onClick={() => setResumeText(SAMPLE_RESUME)} className="text-[11px] px-2 py-0.5 rounded-md border border-[var(--border-color)]">
                        Sample
                      </button>
                      <label className="cursor-pointer inline-flex items-center gap-1 text-[11px] px-2 py-0.5 rounded-md bg-[var(--bg-elevated)] border border-[var(--border-color)]">
                        <Upload className="w-3 h-3" /> Upload
                        <input type="file" accept=".pdf,.docx,.txt,.md,application/pdf,text/plain" onChange={handleResumeUpload} className="hidden" />
                      </label>
                    </div>
                  </div>
                  <textarea
                    rows={4}
                    value={resumeText}
                    onChange={(e) => setResumeText(e.target.value)}
                    placeholder="Paste your resume summary, skills, and projects..."
                    className="w-full p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
                  />
                </div>
              </div>

              <button
                disabled={loading}
                onClick={startInterview}
                className="inline-flex items-center gap-2 px-6 py-3 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] text-white text-sm font-semibold shadow-lg shadow-[#7C3AED]/20"
              >
                <Video className="w-4 h-4" />
                {loading ? "Generating Interview..." : `Start ${selectedRole} AI Video Interview`}
              </button>
            </div>

            {sessions.length > 0 && (
              <div className="surface-card rounded-2xl p-6 space-y-3">
                <h3 className="font-semibold text-base">Interview History</h3>
                <div className="space-y-2">
                  {sessions.slice(0, 6).map((s) => (
                    <div key={s.id} className="p-3 rounded-xl bg-[var(--bg-elevated)] flex flex-wrap justify-between items-center gap-2 text-sm">
                      <button
                        onClick={() => {
                          setActive(s);
                          setActiveQIndex(0);
                        }}
                        className="text-left hover:text-[#06B6D4] font-medium"
                      >
                        {s.jobRole} • {s.interviewType} ({s.difficulty})
                      </button>
                      <div className="flex items-center gap-3">
                        <span className="text-[#06B6D4] font-semibold">{s.overallScore}%</span>
                        <button
                          onClick={() => apiDownload(`/api/interviews/${s.id}/report-pdf`, `QYNTRA-Interview-${s.jobRole}.pdf`)}
                          className="inline-flex items-center gap-1 text-xs px-2.5 py-1 rounded-lg border border-[var(--border-color)] hover:border-[#7C3AED]"
                        >
                          <Download className="w-3.5 h-3.5" /> PDF
                        </button>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </>
        ) : (
          /* Live Video Call Room */
          <div className="space-y-5">
            <div className="surface-card rounded-2xl p-4 flex flex-wrap items-center justify-between gap-3">
              <div>
                <div className="flex items-center gap-2">
                  <span className="w-2.5 h-2.5 rounded-full bg-[#10B981] animate-pulse" />
                  <h2 className="font-bold text-base">{active.jobRole} • {active.interviewType} Interview</h2>
                </div>
                <p className="text-xs text-[var(--text-secondary)] mt-0.5">
                  {activeQIndex === 0 ? "Stage 1: Introduction & Walkthrough" : `Stage 2: ${active.questions[activeQIndex]?.topicTag || "Deep-Dive"}`} • Answered: {answeredCount}/{active.questions.length} • Score: <strong className="text-[#06B6D4]">{active.overallScore}%</strong>
                </p>
              </div>
              <div className="flex flex-wrap gap-1.5">
                {active.questions.map((q, i) => (
                  <button
                    key={q.id}
                    onClick={() => selectQuestion(i)}
                    className={`w-7 h-7 rounded-lg text-xs font-semibold border ${
                      i === activeQIndex
                        ? "border-[#7C3AED] bg-[#7C3AED]/20"
                        : q.answer
                        ? "border-[#10B981] text-[#10B981]"
                        : "border-[var(--border-color)]"
                    }`}
                  >
                    {i + 1}
                  </button>
                ))}
              </div>
            </div>

            {/* 2-Tile Video Call Stage */}
            <div className="grid grid-cols-1 lg:grid-cols-2 gap-4">
              <div className={`surface-card rounded-2xl overflow-hidden relative min-h-[280px] bg-[#0B1020] transition-all duration-500 ${
                aiMood === "impressed"
                  ? "ring-2 ring-[#10B981] shadow-lg shadow-[#10B981]/25"
                  : aiMood === "thinking"
                  ? "ring-2 ring-[#F59E0B] shadow-lg shadow-[#F59E0B]/20"
                  : aiMood === "coaching"
                  ? "ring-2 ring-[#7C3AED] shadow-lg shadow-[#7C3AED]/20"
                  : aiMood === "listening"
                  ? "ring-2 ring-[#10B981]/70 shadow-lg shadow-[#10B981]/15"
                  : isSpeaking
                  ? "ring-2 ring-[#06B6D4] shadow-lg shadow-[#06B6D4]/20"
                  : ""
              }`}>
                <img
                  src="/interviewer.jpg"
                  alt="AI Interviewer"
                  className={`w-full h-72 object-cover object-top transition-transform duration-700 ${
                    isSpeaking
                      ? "scale-[1.04]"
                      : aiMood === "listening" && micLevel > 8
                      ? "scale-[1.02] translate-y-0.5"
                      : aiMood === "impressed"
                      ? "scale-[1.03]"
                      : "scale-100"
                  }`}
                />
                <div className="absolute inset-0 bg-gradient-to-t from-black/85 via-transparent to-black/30 pointer-events-none" />
                <div className="absolute top-3 left-3">
                  <span className="text-[11px] px-2.5 py-1 rounded-full bg-black/60 backdrop-blur-sm text-[#10B981] font-medium flex items-center gap-1.5">
                    <span className="w-2 h-2 rounded-full bg-[#10B981] animate-pulse" />
                    LIVE • {Math.floor(callSeconds / 60).toString().padStart(2, "0")}:{(callSeconds % 60).toString().padStart(2, "0")}
                  </span>
                </div>
                {isSpeaking ? (
                  <div className="absolute top-3 right-3 flex items-end gap-1 px-2.5 py-1.5 rounded-full bg-black/60 backdrop-blur-sm">
                    <span className="w-1 h-2 bg-[#06B6D4] rounded-full animate-bounce" />
                    <span className="w-1 h-4 bg-[#7C3AED] rounded-full animate-bounce [animation-delay:120ms]" />
                    <span className="w-1 h-3 bg-[#06B6D4] rounded-full animate-bounce [animation-delay:240ms]" />
                  </div>
                ) : aiMood === "thinking" ? (
                  <div className="absolute top-3 right-3 flex items-center gap-1 px-2.5 py-1 rounded-full bg-[#F59E0B]/20 border border-[#F59E0B]/40 backdrop-blur-sm text-[11px] text-[#F59E0B] font-semibold">
                    <span className="w-1.5 h-1.5 rounded-full bg-[#F59E0B] animate-ping" />
                    Thinking...
                  </div>
                ) : aiMood === "impressed" ? (
                  <div className="absolute top-3 right-3 px-2.5 py-1 rounded-full bg-[#10B981]/25 border border-[#10B981]/50 backdrop-blur-sm text-[11px] text-[#10B981] font-semibold">
                    😊 Impressed!
                  </div>
                ) : aiMood === "encouraging" ? (
                  <div className="absolute top-3 right-3 px-2.5 py-1 rounded-full bg-[#06B6D4]/25 border border-[#06B6D4]/50 backdrop-blur-sm text-[11px] text-[#06B6D4] font-semibold">
                    👍 Solid Answer
                  </div>
                ) : aiMood === "coaching" ? (
                  <div className="absolute top-3 right-3 px-2.5 py-1 rounded-full bg-[#7C3AED]/25 border border-[#7C3AED]/50 backdrop-blur-sm text-[11px] text-purple-200 font-semibold">
                    🤔 Let&apos;s Improve
                  </div>
                ) : null}

                {reactionCue && (
                  <div className="absolute bottom-14 left-3 right-3 flex">
                    <span className={`text-[11px] px-3 py-1 rounded-full backdrop-blur-md border font-medium ${
                      aiMood === "impressed"
                        ? "bg-[#10B981]/20 border-[#10B981]/40 text-[#6EE7B7]"
                        : aiMood === "thinking"
                        ? "bg-[#F59E0B]/20 border-[#F59E0B]/40 text-[#FCD34D]"
                        : aiMood === "coaching"
                        ? "bg-[#7C3AED]/25 border-[#7C3AED]/40 text-purple-200"
                        : aiMood === "encouraging"
                        ? "bg-[#06B6D4]/20 border-[#06B6D4]/40 text-[#67E8F9]"
                        : "bg-black/60 border-white/15 text-slate-200"
                    }`}>
                      {reactionCue}
                    </span>
                  </div>
                )}

                <div className="absolute bottom-3 left-3 right-3">
                  <div className="text-sm font-semibold text-white">Arjun Kapoor · Senior Engineering Lead</div>
                  <div className="text-xs text-[#06B6D4]">
                    {isSpeaking
                      ? "Speaking to you..."
                      : aiMood === "thinking"
                      ? "Analyzing your response..."
                      : aiMood === "listening"
                      ? "Listening closely & nodding..."
                      : aiMood === "impressed"
                      ? "Loved that explanation!"
                      : aiMood === "encouraging"
                      ? "Good effort — ready for next?"
                      : aiMood === "coaching"
                      ? "Sharing a better way to answer"
                      : "Listening to your response"}
                  </div>
                </div>
              </div>

              <div className={`surface-card rounded-2xl overflow-hidden flex flex-col items-center justify-center min-h-[280px] relative bg-[#0B1020] ${isListening ? "ring-2 ring-[#10B981]" : ""}`}>
                <canvas ref={canvasRef} className="hidden" />
                <span className="absolute top-3 left-3 z-10 text-[11px] px-2.5 py-1 rounded-full bg-black/60 backdrop-blur-sm text-white font-medium">
                  {user?.fullName || "Candidate"} (You)
                </span>
                <span
                  className={`absolute top-3 right-3 z-10 text-[11px] px-2.5 py-1 rounded-full backdrop-blur-sm font-medium ${
                    faceStatus === "verified"
                      ? "bg-[#10B981]/25 text-[#10B981]"
                      : faceStatus === "not_visible"
                      ? "bg-red-500/30 text-red-300"
                      : faceStatus === "checking"
                      ? "bg-[#06B6D4]/25 text-[#06B6D4]"
                      : "bg-amber-500/25 text-amber-300"
                  }`}
                >
                  {faceStatus === "verified"
                    ? "Face Verified ✓"
                    : faceStatus === "not_visible"
                    ? "Face Not Visible ⚠"
                    : faceStatus === "checking"
                    ? "Verifying Face..."
                    : "Camera Off ⚠"}
                </span>
                {cameraOn ? (
                  <video ref={videoRef} autoPlay muted playsInline className="w-full h-72 object-cover scale-x-[-1]" />
                ) : (
                  <div className="flex flex-col items-center justify-center p-6 text-center h-72">
                    <div className="w-20 h-20 rounded-full bg-[#1F2937] flex items-center justify-center text-[#9CA3AF]">
                      <UserIcon className="w-9 h-9" />
                    </div>
                    <p className="text-xs text-amber-300 mt-3">Camera is off. Turn on your camera so the interviewer can see your face.</p>
                  </div>
                )}
              </div>
            </div>

            {/* Live AI Interviewer Conversation & Feedback Feed */}
            {interviewerLog.length > 0 && (
              <div className="surface-card rounded-2xl p-4 space-y-2 max-h-40 overflow-y-auto">
                <div className="text-[11px] font-semibold uppercase tracking-wider text-[#06B6D4]">
                  Live Interviewer Voice & Status Log
                </div>
                {interviewerLog.map((entry, idx) => (
                  <div key={idx} className={`text-xs flex gap-2 ${entry.role === "system" ? "text-amber-300" : "text-[var(--text-secondary)]"}`}>
                    <span className="font-mono text-[10px] opacity-60 shrink-0">{entry.time}</span>
                    <span><strong>{entry.role === "system" ? "Camera Check:" : "Arjun Kapoor:"}</strong> {entry.text}</span>
                  </div>
                ))}
              </div>
            )}

            {/* Video Call Controls */}
            <div className="space-y-2">
              <div className="flex flex-wrap items-center justify-center gap-3">
                <button type="button" onClick={toggleCamera} className={`inline-flex items-center gap-2 px-4 py-2.5 rounded-xl text-xs font-semibold border ${cameraOn ? "border-[#10B981]/50 bg-[#10B981]/15 text-[#10B981]" : "surface-card"}`}>
                  {cameraOn ? <Video className="w-4 h-4" /> : <VideoOff className="w-4 h-4" />}
                  {cameraOn ? "Camera ON" : "Camera OFF"}
                </button>

                <button type="button" onClick={() => void toggleListening(false)} className={`inline-flex items-center gap-2 px-4 py-2.5 rounded-xl text-xs font-semibold border ${isListening ? "border-[#10B981] bg-[#10B981]/20 text-[#10B981]" : "border-[#06B6D4]/40 bg-[#06B6D4]/10 text-[#06B6D4]"}`}>
                  {isListening ? <MicOff className="w-4 h-4" /> : <Mic className="w-4 h-4" />}
                  {isListening ? `Mic ON (${micLevel}%) — Stop` : speechSupported ? "Speak Answer (Mic)" : "Enable Mic"}
                </button>

                <button type="button" onClick={() => { if (voiceEnabled) stopSpeaking(); setVoiceEnabled((v) => !v); }} className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl text-xs font-semibold surface-card">
                  {voiceEnabled ? <Volume2 className="w-4 h-4 text-[#06B6D4]" /> : <VolumeX className="w-4 h-4" />}
                  AI Voice: {voiceEnabled ? `ON (${voiceLabel})` : "OFF"}
                </button>

                <button type="button" onClick={() => setConfirmEnd(true)} className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl text-xs font-semibold bg-red-500/15 text-red-400 border border-red-500/30 hover:bg-red-500/25">
                  <PhoneOff className="w-4 h-4" /> End Call
                </button>
              </div>

              {micError && (
                <div className="max-w-2xl mx-auto rounded-xl border border-red-500/30 bg-red-500/10 px-4 py-2 text-xs text-red-400 text-center">
                  {micError}
                </div>
              )}
              {isListening && !micError && (
                <div className="max-w-md mx-auto rounded-xl border border-[#10B981]/30 bg-[#10B981]/10 px-4 py-1.5 text-xs text-[#10B981] text-center font-medium">
                  Listening live — speak your answer now ({micLevel}% audio level)
                </div>
              )}
            </div>

            {/* Question & Answer Evaluation */}
            {(() => {
              const q = active.questions[activeQIndex];
              return (
                <div className="surface-card rounded-2xl p-6 space-y-4">
                  <div className="p-4 rounded-xl bg-[var(--bg-elevated)] flex items-start justify-between gap-4">
                    <div>
                      <span className="text-[11px] font-semibold text-[#06B6D4] uppercase">{q.topicTag}</span>
                      <div className="font-medium text-base mt-0.5">Q{activeQIndex + 1}. {q.questionText}</div>
                    </div>
                    <button type="button" onClick={() => (isSpeaking ? stopSpeaking() : speakText(q.questionText))} className="p-2 rounded-lg border border-[var(--border-color)] text-[#06B6D4] shrink-0">
                      {isSpeaking ? <VolumeX className="w-4 h-4" /> : <Volume2 className="w-4 h-4" />}
                    </button>
                  </div>

                  {q.answer ? (
                    <div
                      className={`space-y-3 p-4 rounded-xl border ${
                        q.answer.scoreOutOf10 < 6
                          ? "border-amber-500/40 bg-amber-500/5"
                          : "border-[#06B6D4]/30 bg-[#06B6D4]/5"
                      }`}
                    >
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="flex flex-wrap gap-4 text-sm font-semibold">
                          <span className={q.answer.scoreOutOf10 < 6 ? "text-amber-400" : "text-[#7C3AED]"}>
                            Score: {q.answer.scoreOutOf10}/10
                          </span>
                          <span className="text-[#10B981]">Technical: {q.answer.technicalScore}%</span>
                          <span className="text-[#06B6D4]">Communication: {q.answer.communicationScore}%</span>
                        </div>
                        <span
                          className={`text-[11px] font-semibold px-2.5 py-0.5 rounded-full ${
                            q.answer.scoreOutOf10 < 6
                              ? "bg-amber-500/20 text-amber-400 border border-amber-500/30"
                              : "bg-[#10B981]/20 text-[#10B981] border border-[#10B981]/30"
                          }`}
                        >
                          {q.answer.scoreOutOf10 < 6 ? "Needs Correction — AI Explanation" : "Strong Answer ✓"}
                        </span>
                      </div>
                      <p className="text-xs text-[var(--text-secondary)]"><strong>Your Answer:</strong> {q.answer.userAnswerText}</p>
                      <p className="text-xs text-[var(--text-secondary)]"><strong>Technical Feedback:</strong> {q.answer.technicalFeedback}</p>
                      <p className="text-xs text-[var(--text-secondary)]"><strong>Communication Feedback:</strong> {q.answer.communicationFeedback}</p>
                      {q.answer.mistakes && q.answer.mistakes.length > 0 && (
                        <p className="text-xs text-red-400"><strong>What Went Wrong:</strong> {q.answer.mistakes.join(" • ")}</p>
                      )}
                      {q.answer.missingPoints.length > 0 && (
                        <p className="text-xs text-[#F59E0B]"><strong>Missing Points:</strong> {q.answer.missingPoints.join(" • ")}</p>
                      )}
                      {q.answer.suggestions && q.answer.suggestions.length > 0 && (
                        <p className="text-xs text-[var(--text-secondary)]"><strong>How to Improve:</strong> {q.answer.suggestions.join(" • ")}</p>
                      )}
                      <div className="p-3 rounded-lg bg-[var(--bg-secondary)] text-xs">
                        <strong className="text-[#06B6D4] flex items-center gap-1 mb-1">
                          <Sparkles className="w-3.5 h-3.5" />{" "}
                          {q.answer.scoreOutOf10 < 6 ? "Correct Explanation & Sample Answer" : "Improved Sample Answer"}
                        </strong>
                        {q.answer.suggestedImprovedAnswer}
                      </div>

                      <div className="flex justify-between pt-2">
                        <button disabled={activeQIndex === 0} onClick={() => selectQuestion(activeQIndex - 1)} className="inline-flex items-center gap-1 px-3 py-1.5 rounded-lg border border-[var(--border-color)] text-xs disabled:opacity-40">
                          <ArrowLeft className="w-3.5 h-3.5" /> Previous
                        </button>
                        {activeQIndex < active.questions.length - 1 && (
                          <button onClick={() => selectQuestion(activeQIndex + 1)} className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold">
                            Next Question <ArrowRight className="w-3.5 h-3.5" />
                          </button>
                        )}
                      </div>
                    </div>
                  ) : (
                    <div className="space-y-3">
                      {interimText && <div className="text-xs text-[#06B6D4] italic">Live transcript: “{interimText}”</div>}
                      <textarea
                        rows={4}
                        value={answerText}
                        onChange={(e) => {
                          setAnswerText(e.target.value);
                          lastActivityRef.current = Date.now();
                        }}
                        placeholder="Speak using 'Speak Answer (Mic)' above or type your response..."
                        className="w-full p-3 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
                      />
                      <div className="flex justify-between items-center">
                        <button disabled={activeQIndex === 0} onClick={() => selectQuestion(activeQIndex - 1)} className="inline-flex items-center gap-1 px-3 py-2 rounded-xl border border-[var(--border-color)] text-xs disabled:opacity-40">
                          <ArrowLeft className="w-3.5 h-3.5" /> Previous
                        </button>
                        <button disabled={loading || answerText.trim().length < 2} onClick={submitAnswer} className="px-5 py-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] disabled:opacity-50 text-white text-sm font-semibold">
                          {loading ? "Evaluating..." : "Submit Answer"}
                        </button>
                      </div>
                    </div>
                  )}

                  {active.status === "Completed" && (
                    <div className="p-4 rounded-xl border border-[#10B981]/40 bg-[#10B981]/10 space-y-2">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="flex items-center gap-2 text-[#10B981] font-semibold text-sm">
                          <CheckCircle2 className="w-4 h-4" />
                          Interview Completed — Overall Score: {active.overallScore}%
                        </div>
                        <button
                          onClick={() => apiDownload(`/api/interviews/${active.id}/report-pdf`, `QYNTRA-Interview-${active.jobRole}.pdf`)}
                          className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg bg-[#7C3AED] text-white text-xs font-semibold"
                        >
                          <Download className="w-3.5 h-3.5" /> Download PDF Report
                        </button>
                      </div>
                      {active.feedbackSummary && <p className="text-xs text-[var(--text-secondary)]">{active.feedbackSummary}</p>}
                    </div>
                  )}
                </div>
              );
            })()}
          </div>
        )}
      </div>

      <ConfirmDialog
        open={confirmEnd}
        title="End Interview Call?"
        message="Your answered questions are saved in your Interview History."
        confirmLabel="End Call"
        onCancel={() => setConfirmEnd(false)}
        onConfirm={() => {
          setConfirmEnd(false);
          stopAllMedia();
          setActive(null);
        }}
      />
    </DashboardShell>
  );
}
