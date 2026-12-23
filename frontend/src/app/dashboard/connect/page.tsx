"use client";

import React, { useEffect, useMemo, useRef, useState } from "react";
import * as signalR from "@microsoft/signalr";
import { DashboardShell } from "@/components/DashboardShell";
import { ConfirmDialog, LoadingSkeleton } from "@/components/UIHelpers";
import { API_BASE, apiFetch } from "@/lib/api";
import { useAuth, useToast } from "@/context/Providers";
import {
  Archive,
  ArrowLeft,
  Ban,
  Bell,
  Check,
  CheckCheck,
  Copy,
  Edit3,
  FileText,
  Flag,
  Forward,
  Info,
  Mic,
  Paperclip,
  Phone,
  Pin,
  Plus,
  Reply,
  Search,
  Send,
  Shield,
  Smile,
  Square,
  Trash2,
  UserPlus,
  Users,
  Video,
  X,
} from "lucide-react";

interface ConnectUser {
  id: string;
  displayName: string;
  handle: string;
  avatarUrl?: string;
  bio?: string;
  currentRole?: string;
  targetRole?: string;
  isOnline: boolean;
  lastSeenAt?: string;
  isBlockedByMe: boolean;
}

interface Participant {
  userId: string;
  displayName: string;
  handle: string;
  avatarUrl?: string;
  role: string;
  isOnline: boolean;
  lastSeenAt?: string;
  lastReadAt?: string;
}

interface Conversation {
  id: string;
  isGroup: boolean;
  title: string;
  description?: string;
  avatarUrl?: string;
  peerUserId?: string;
  peerIsOnline: boolean;
  peerLastSeenAt?: string;
  lastMessageText?: string;
  lastMessageAt?: string;
  lastMessageSenderId?: string;
  unreadCount: number;
  isPinned: boolean;
  isArchived: boolean;
  isBlocked: boolean;
  myRole: string;
  participants: Participant[];
}

interface Message {
  id: string;
  conversationId: string;
  senderId: string;
  senderName: string;
  senderAvatarUrl?: string;
  content: string;
  messageType: "text" | "image" | "video" | "audio" | "document";
  attachmentUrl?: string;
  attachmentName?: string;
  attachmentMimeType?: string;
  attachmentSizeBytes?: number;
  replyTo?: { id: string; senderName: string; content: string; messageType: string };
  isForwarded: boolean;
  isEdited: boolean;
  isDeletedForEveryone: boolean;
  reactions: Record<string, string[]>;
  deliveryStatus: "sent" | "delivered" | "read";
  createdAt: string;
}

const EMOJIS = ["👍", "❤️", "😂", "🔥", "🎉", "👏", "🙏", "💡", "😮", "🤝"];

function formatTime(iso?: string) {
  if (!iso) return "";
  const d = new Date(iso);
  return d.toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
}

function formatLastSeen(iso?: string) {
  if (!iso) return "Last seen hidden";
  const d = new Date(iso);
  return `Last seen ${d.toLocaleDateString([], { month: "short", day: "numeric" })} ${formatTime(iso)}`;
}

function absUrl(url?: string) {
  if (!url) return "";
  return url.startsWith("http") ? url : `${API_BASE}${url}`;
}

export default function QyntraConnectPage() {
  const { user } = useAuth();
  const { showToast } = useToast();

  const [loading, setLoading] = useState(true);
  const [conversations, setConversations] = useState<Conversation[]>([]);
  const [activeId, setActiveId] = useState<string | null>(null);
  const [messages, setMessages] = useState<Message[]>([]);
  const [loadingMsgs, setLoadingMsgs] = useState(false);

  // Filters & Panels
  const [chatTab, setChatTab] = useState<"all" | "unread" | "groups" | "archived">("all");
  const [searchChat, setSearchChat] = useState("");
  const [showInfo, setShowInfo] = useState(false);

  // Modals
  const [showContacts, setShowContacts] = useState(false);
  const [contactSearch, setContactSearch] = useState("");
  const [contacts, setContacts] = useState<ConnectUser[]>([]);
  const [showGroupModal, setShowGroupModal] = useState(false);
  const [groupName, setGroupName] = useState("");
  const [groupDesc, setGroupDesc] = useState("");
  const [groupMembers, setGroupMembers] = useState<string[]>([]);
  const [showPrivacy, setShowPrivacy] = useState(false);
  const [privacy, setPrivacy] = useState({ showLastSeen: true, showOnlineStatus: true });
  const [myHandle, setMyHandle] = useState("");
  const [handleInput, setHandleInput] = useState("");
  const [savingHandle, setSavingHandle] = useState(false);
  const [forwardMsg, setForwardMsg] = useState<Message | null>(null);
  const [deleteConvId, setDeleteConvId] = useState<string | null>(null);

  // Composer State
  const [text, setText] = useState("");
  const [replyTo, setReplyTo] = useState<Message | null>(null);
  const [editingMsg, setEditingMsg] = useState<Message | null>(null);
  const [showEmojiPicker, setShowEmojiPicker] = useState(false);
  const [sending, setSending] = useState(false);

  // Voice Note Recorder
  const [recording, setRecording] = useState(false);
  const mediaRecorderRef = useRef<MediaRecorder | null>(null);
  const audioChunksRef = useRef<Blob[]>([]);
  const fileInputRef = useRef<HTMLInputElement | null>(null);

  // Real-time SignalR & Typing
  const hubRef = useRef<signalR.HubConnection | null>(null);
  const activeIdRef = useRef<string | null>(null);
  const typingTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const [typingMap, setTypingMap] = useState<Record<string, string>>({});
  const [connStatus, setConnStatus] = useState<"connecting" | "live" | "offline">("connecting");

  const bottomRef = useRef<HTMLDivElement | null>(null);

  const activeConv = useMemo(
    () => conversations.find((c) => c.id === activeId) || null,
    [conversations, activeId]
  );

  useEffect(() => {
    activeIdRef.current = activeId;
  }, [activeId]);

  const loadConversations = async () => {
    try {
      const list = await apiFetch<Conversation[]>("/api/connect/conversations");
      setConversations(list);
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to load chats", "error");
    } finally {
      setLoading(false);
    }
  };

  const loadContacts = async (q = "") => {
    try {
      const list = await apiFetch<ConnectUser[]>(`/api/connect/users${q ? `?search=${encodeURIComponent(q)}` : ""}`);
      setContacts(list);
    } catch {
      // ignore
    }
  };

  // Init SignalR WebSocket Hub
  useEffect(() => {
    loadConversations();
    apiFetch<{ showLastSeen: boolean; showOnlineStatus: boolean }>("/api/connect/privacy")
      .then(setPrivacy)
      .catch(() => {});
    apiFetch<{ handle: string; isCustom: boolean }>("/api/connect/my-handle")
      .then((h) => {
        setMyHandle(h.handle);
        setHandleInput(h.handle);
      })
      .catch(() => {});

    const token = typeof window !== "undefined" ? localStorage.getItem("qyntra_access_token") : null;
    if (!token) return;

    const conn = new signalR.HubConnectionBuilder()
      .withUrl(`${API_BASE}/hubs/connect`, {
        accessTokenFactory: () => localStorage.getItem("qyntra_access_token") || "",
      })
      .withAutomaticReconnect()
      .build();

    conn.on("ReceiveMessage", (msg: Message) => {
      const current = activeIdRef.current;
      if (msg.conversationId === current) {
        setMessages((prev) => (prev.some((m) => m.id === msg.id) ? prev : [...prev, msg]));
        if (msg.senderId !== user?.id) {
          apiFetch(`/api/connect/conversations/${msg.conversationId}/read`, { method: "POST" }).catch(() => {});
        }
      } else if (msg.senderId !== user?.id && typeof window !== "undefined" && "Notification" in window && Notification.permission === "granted") {
        new Notification(msg.senderName, { body: msg.content });
      }
      loadConversations();
    });

    conn.on("MessageUpdated", (msg: Message) => {
      if (msg.conversationId === activeIdRef.current) {
        setMessages((prev) => prev.map((m) => (m.id === msg.id ? msg : m)));
      }
    });

    conn.on("TypingStatus", (evt: { conversationId: string; userId: string; userName: string; isTyping: boolean }) => {
      if (evt.userId === user?.id) return;
      setTypingMap((prev) => {
        const next = { ...prev };
        if (evt.isTyping) next[evt.conversationId] = evt.userName;
        else delete next[evt.conversationId];
        return next;
      });
    });

    conn.on("ReadReceipt", (evt: { conversationId: string; userId: string; readAt: string }) => {
      if (evt.conversationId === activeIdRef.current && evt.userId !== user?.id) {
        setMessages((prev) =>
          prev.map((m) => (m.senderId === user?.id ? { ...m, deliveryStatus: "read" } : m))
        );
      }
    });

    conn.on("PresenceChanged", (evt: { userId: string; isOnline: boolean; lastSeenAt?: string }) => {
      setConversations((prev) =>
        prev.map((c) =>
          c.peerUserId === evt.userId
            ? { ...c, peerIsOnline: evt.isOnline, peerLastSeenAt: evt.lastSeenAt ?? c.peerLastSeenAt }
            : c
        )
      );
    });

    conn.on("ConversationAdded", () => loadConversations());

    conn.onreconnecting(() => setConnStatus("connecting"));
    conn.onreconnected(() => setConnStatus("live"));
    conn.onclose(() => setConnStatus("offline"));

    conn
      .start()
      .then(() => setConnStatus("live"))
      .catch(() => setConnStatus("offline"));

    hubRef.current = conn;
    return () => {
      conn.stop().catch(() => {});
    };
  }, [user?.id]);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages]);

  const openConversation = async (id: string) => {
    if (activeId && hubRef.current?.state === signalR.HubConnectionState.Connected) {
      hubRef.current.invoke("LeaveConversation", activeId).catch(() => {});
    }
    setActiveId(id);
    setReplyTo(null);
    setEditingMsg(null);
    setLoadingMsgs(true);
    try {
      const list = await apiFetch<Message[]>(`/api/connect/conversations/${id}/messages`);
      setMessages(list);
      await apiFetch(`/api/connect/conversations/${id}/read`, { method: "POST" });
      setConversations((prev) => prev.map((c) => (c.id === id ? { ...c, unreadCount: 0 } : c)));
      if (hubRef.current?.state === signalR.HubConnectionState.Connected) {
        hubRef.current.invoke("JoinConversation", id).catch(() => {});
      }
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not open conversation", "error");
    } finally {
      setLoadingMsgs(false);
    }
  };

  const handleTyping = (val: string) => {
    setText(val);
    if (!activeId || hubRef.current?.state !== signalR.HubConnectionState.Connected) return;
    hubRef.current.invoke("SendTyping", activeId, val.length > 0).catch(() => {});
    if (typingTimerRef.current) clearTimeout(typingTimerRef.current);
    typingTimerRef.current = setTimeout(() => {
      hubRef.current?.invoke("SendTyping", activeId, false).catch(() => {});
    }, 1800);
  };

  const sendMessage = async () => {
    if (!activeId || !text.trim() || sending) return;
    setSending(true);
    try {
      if (editingMsg) {
        const updated = await apiFetch<Message>(`/api/connect/messages/${editingMsg.id}`, {
          method: "PATCH",
          body: JSON.stringify({ content: text.trim() }),
        });
        setMessages((prev) => prev.map((m) => (m.id === updated.id ? updated : m)));
        setEditingMsg(null);
      } else {
        const sent = await apiFetch<Message>(`/api/connect/conversations/${activeId}/messages`, {
          method: "POST",
          body: JSON.stringify({ content: text.trim(), replyToMessageId: replyTo?.id || null }),
        });
        setMessages((prev) => (prev.some((m) => m.id === sent.id) ? prev : [...prev, sent]));
        loadConversations();
      }
      setText("");
      setReplyTo(null);
      setShowEmojiPicker(false);
      hubRef.current?.invoke("SendTyping", activeId, false).catch(() => {});
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Message failed", "error");
    } finally {
      setSending(false);
    }
  };

  const handleFileUpload = async (file: File) => {
    if (!activeId) return;
    if (file.size > 10 * 1024 * 1024) {
      showToast("File must be 10 MB or less.", "error");
      return;
    }
    const form = new FormData();
    form.append("file", file);
    if (replyTo) form.append("replyToMessageId", replyTo.id);
    setSending(true);
    try {
      const token = localStorage.getItem("qyntra_access_token");
      const resp = await fetch(`${API_BASE}/api/connect/conversations/${activeId}/upload`, {
        method: "POST",
        headers: token ? { Authorization: `Bearer ${token}` } : {},
        body: form,
      });
      if (!resp.ok) {
        const err = await resp.json().catch(() => ({ message: "Upload failed" }));
        throw new Error(err.message || "Upload failed");
      }
      const sent: Message = await resp.json();
      setMessages((prev) => (prev.some((m) => m.id === sent.id) ? prev : [...prev, sent]));
      setReplyTo(null);
      loadConversations();
    } catch (err) {
      showToast(err instanceof Error ? err.message : "File upload failed", "error");
    } finally {
      setSending(false);
    }
  };

  const toggleVoiceNote = async () => {
    if (recording) {
      mediaRecorderRef.current?.stop();
      setRecording(false);
      return;
    }
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      const mr = new MediaRecorder(stream);
      audioChunksRef.current = [];
      mr.ondataavailable = (e) => {
        if (e.data.size > 0) audioChunksRef.current.push(e.data);
      };
      mr.onstop = () => {
        stream.getTracks().forEach((t) => t.stop());
        const blob = new Blob(audioChunksRef.current, { type: "audio/webm" });
        const file = new File([blob], `voice-${Date.now()}.webm`, { type: "audio/webm" });
        void handleFileUpload(file);
      };
      mediaRecorderRef.current = mr;
      mr.start();
      setRecording(true);
    } catch {
      showToast("Microphone permission required to record voice notes.", "warning");
    }
  };

  const startDirectChat = async (targetUserId: string) => {
    try {
      const conv = await apiFetch<Conversation>("/api/connect/conversations/direct", {
        method: "POST",
        body: JSON.stringify({ targetUserId }),
      });
      setShowContacts(false);
      await loadConversations();
      await openConversation(conv.id);
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not start chat", "error");
    }
  };

  const createGroup = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!groupName.trim()) return;
    try {
      const conv = await apiFetch<Conversation>("/api/connect/conversations/group", {
        method: "POST",
        body: JSON.stringify({ groupName: groupName.trim(), groupDescription: groupDesc.trim() || null, memberIds: groupMembers }),
      });
      setShowGroupModal(false);
      setGroupName("");
      setGroupDesc("");
      setGroupMembers([]);
      await loadConversations();
      await openConversation(conv.id);
      showToast("Study group created!", "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Failed to create group", "error");
    }
  };

  const toggleReact = async (msgId: string, emoji: string) => {
    try {
      const updated = await apiFetch<Message>(`/api/connect/messages/${msgId}/react`, {
        method: "POST",
        body: JSON.stringify({ emoji }),
      });
      setMessages((prev) => prev.map((m) => (m.id === updated.id ? updated : m)));
    } catch {}
  };

  const deleteMessage = async (msgId: string) => {
    try {
      await apiFetch(`/api/connect/messages/${msgId}`, { method: "DELETE" });
      setMessages((prev) =>
        prev.map((m) => (m.id === msgId ? { ...m, isDeletedForEveryone: true, content: "This message was deleted.", attachmentUrl: undefined } : m))
      );
    } catch {}
  };

  const updateState = async (convId: string, patch: { isPinned?: boolean; isArchived?: boolean }) => {
    await apiFetch(`/api/connect/conversations/${convId}/state`, {
      method: "PATCH",
      body: JSON.stringify(patch),
    });
    loadConversations();
  };

  const forwardToConversation = async (targetConvId: string) => {
    if (!forwardMsg) return;
    try {
      await apiFetch(`/api/connect/conversations/${targetConvId}/messages`, {
        method: "POST",
        body: JSON.stringify({ content: forwardMsg.content, isForwarded: true }),
      });
      setForwardMsg(null);
      showToast("Message forwarded!", "success");
      loadConversations();
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Forward failed", "error");
    }
  };

  const saveHandle = async () => {
    const cleaned = handleInput.trim().replace(/^@+/, "").toLowerCase();
    if (!/^[a-z0-9_]{3,24}$/.test(cleaned)) {
      showToast("Username must be 3–24 chars (letters, numbers, _).", "warning");
      return;
    }
    setSavingHandle(true);
    try {
      const res = await apiFetch<{ handle: string; isCustom: boolean }>("/api/connect/my-handle", {
        method: "PUT",
        body: JSON.stringify({ handle: cleaned }),
      });
      setMyHandle(res.handle);
      setHandleInput(res.handle);
      showToast(`Username updated to @${res.handle}!`, "success");
    } catch (err) {
      showToast(err instanceof Error ? err.message : "Could not update username", "error");
    } finally {
      setSavingHandle(false);
    }
  };

  const savePrivacy = async () => {
    await apiFetch("/api/connect/privacy", { method: "PUT", body: JSON.stringify(privacy) });
    setShowPrivacy(false);
    showToast("Privacy settings updated.", "success");
  };

  const requestBrowserNotifications = async () => {
    if (typeof window === "undefined" || !("Notification" in window)) {
      showToast("Browser notifications not supported.", "warning");
      return;
    }
    const perm = await Notification.requestPermission();
    showToast(perm === "granted" ? "Browser notifications enabled!" : "Notification permission declined.", perm === "granted" ? "success" : "info");
  };

  const filteredChats = useMemo(() => {
    const q = searchChat.trim().toLowerCase();
    return conversations.filter((c) => {
      if (chatTab === "archived" ? !c.isArchived : c.isArchived) return false;
      if (chatTab === "unread" && c.unreadCount === 0) return false;
      if (chatTab === "groups" && !c.isGroup) return false;
      if (q && !c.title.toLowerCase().includes(q) && !(c.lastMessageText || "").toLowerCase().includes(q)) return false;
      return true;
    });
  }, [conversations, chatTab, searchChat]);

  const renderTicks = (m: Message) => {
    if (m.senderId !== user?.id) return null;
    if (m.deliveryStatus === "read") return <CheckCheck className="w-3.5 h-3.5 text-sky-400" />;
    if (m.deliveryStatus === "delivered") return <CheckCheck className="w-3.5 h-3.5 opacity-75" />;
    return <Check className="w-3.5 h-3.5 opacity-75" />;
  };

  return (
    <DashboardShell>
      {loading ? (
        <LoadingSkeleton rows={4} />
      ) : (
        <div className="surface-card rounded-2xl overflow-hidden flex h-[calc(100vh-8.5rem)] min-h-[580px]">
          {/* LEFT PANEL: Chat List */}
          <aside className={`${activeId ? "hidden md:flex" : "flex"} flex-col w-full md:w-80 shrink-0 border-r border-[var(--border-color)] bg-[var(--bg-secondary)]`}>
            <div className="p-3.5 border-b border-[var(--border-color)] space-y-3">
              <div className="flex items-center justify-between">
                <div>
                  <div className="flex items-center gap-2">
                    <h1 className="font-bold text-base">QYNTRA Connect</h1>
                    <span className={`w-2 h-2 rounded-full ${connStatus === "live" ? "bg-[#10B981]" : connStatus === "connecting" ? "bg-amber-400" : "bg-red-400"}`} title={`Realtime: ${connStatus}`} />
                  </div>
                  <button
                    type="button"
                    onClick={() => setShowPrivacy(true)}
                    className="inline-flex items-center gap-1 mt-0.5 px-2 py-0.5 rounded-full bg-[#06B6D4]/10 border border-[#06B6D4]/25 text-[11px] font-mono text-[#06B6D4] hover:bg-[#06B6D4]/20 cursor-pointer"
                    title="Create or edit your unique @username"
                  >
                    {myHandle ? `@${myHandle}` : "Set @username"}
                    <Edit3 className="w-2.5 h-2.5" />
                  </button>
                </div>
                <div className="flex items-center gap-1">
                  <button type="button" onClick={requestBrowserNotifications} className="p-1.5 rounded-lg hover:bg-[var(--bg-elevated)] text-[var(--text-secondary)] cursor-pointer" title="Enable Browser Notifications">
                    <Bell className="w-4 h-4" />
                  </button>
                  <button type="button" onClick={() => setShowPrivacy(true)} className="p-1.5 rounded-lg hover:bg-[var(--bg-elevated)] text-[var(--text-secondary)] cursor-pointer" title="Privacy Settings">
                    <Shield className="w-4 h-4" />
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setShowGroupModal(true);
                      loadContacts("");
                    }}
                    className="p-1.5 rounded-lg hover:bg-[var(--bg-elevated)] text-[var(--text-secondary)] cursor-pointer"
                    title="New Study Group"
                  >
                    <Users className="w-4 h-4" />
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setShowContacts(true);
                      loadContacts("");
                    }}
                    className="p-1.5 rounded-lg bg-[#7C3AED] text-white cursor-pointer"
                    title="New Chat"
                  >
                    <Plus className="w-4 h-4" />
                  </button>
                </div>
              </div>

              <div className="relative">
                <Search className="w-4 h-4 text-[var(--text-secondary)] absolute left-3 top-2.5" />
                <input
                  value={searchChat}
                  onChange={(e) => setSearchChat(e.target.value)}
                  placeholder="Search chats..."
                  className="w-full pl-9 pr-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-xs focus:outline-none focus:border-[#7C3AED]"
                />
              </div>

              <div className="flex gap-1">
                {(["all", "unread", "groups", "archived"] as const).map((t) => (
                  <button
                    key={t}
                    type="button"
                    onClick={() => setChatTab(t)}
                    className={`flex-1 py-1 rounded-lg text-[11px] font-medium capitalize cursor-pointer ${
                      chatTab === t ? "bg-[#7C3AED]/15 text-[#7C3AED] dark:text-[#22D3EE]" : "text-[var(--text-secondary)] hover:bg-[var(--bg-elevated)]"
                    }`}
                  >
                    {t}
                  </button>
                ))}
              </div>
            </div>

            <div className="flex-1 overflow-y-auto divide-y divide-[var(--border-color)]">
              {filteredChats.length === 0 ? (
                <div className="p-6 text-center space-y-2 text-xs text-[var(--text-secondary)]">
                  <p>No conversations here yet.</p>
                  <button
                    type="button"
                    onClick={() => {
                      setShowContacts(true);
                      loadContacts("");
                    }}
                    className="text-[#06B6D4] font-semibold hover:underline cursor-pointer"
                  >
                    Search users &amp; start chatting →
                  </button>
                </div>
              ) : (
                filteredChats.map((c) => (
                  <div
                    key={c.id}
                    onClick={() => openConversation(c.id)}
                    className={`p-3 flex items-center gap-3 cursor-pointer transition-colors ${
                      activeId === c.id ? "bg-[#7C3AED]/10" : "hover:bg-[var(--bg-elevated)]"
                    }`}
                  >
                    <div className="relative shrink-0">
                      <div className="w-10 h-10 rounded-full bg-gradient-to-br from-[#7C3AED] to-[#06B6D4] text-white text-xs font-bold flex items-center justify-center">
                        {c.isGroup ? <Users className="w-4 h-4" /> : c.title.slice(0, 2).toUpperCase()}
                      </div>
                      {!c.isGroup && c.peerIsOnline && (
                        <span className="w-2.5 h-2.5 rounded-full bg-[#10B981] border-2 border-[var(--bg-secondary)] absolute bottom-0 right-0" />
                      )}
                    </div>
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center justify-between gap-2">
                        <span className="font-semibold text-xs truncate flex items-center gap-1">
                          {c.isPinned && <Pin className="w-3 h-3 text-[#06B6D4] shrink-0" />}
                          {c.title}
                        </span>
                        <span className="text-[10px] text-[var(--text-secondary)] shrink-0">{formatTime(c.lastMessageAt)}</span>
                      </div>
                      <div className="flex items-center justify-between gap-2 mt-0.5">
                        <span className="text-[11px] text-[var(--text-secondary)] truncate">
                          {typingMap[c.id] ? <em className="text-[#10B981]">{typingMap[c.id]} is typing...</em> : c.lastMessageText || "No messages yet"}
                        </span>
                        {c.unreadCount > 0 && (
                          <span className="px-1.5 py-0.5 rounded-full bg-[#10B981] text-white text-[10px] font-bold shrink-0">
                            {c.unreadCount}
                          </span>
                        )}
                      </div>
                    </div>
                  </div>
                ))
              )}
            </div>
          </aside>

          {/* MIDDLE PANEL: Active Conversation */}
          <main className={`${activeId ? "flex" : "hidden md:flex"} flex-1 flex-col min-w-0 bg-[var(--bg-primary)]`}>
            {!activeConv ? (
              <div className="flex-1 flex flex-col items-center justify-center p-8 text-center space-y-3">
                <div className="w-16 h-16 rounded-2xl bg-[#7C3AED]/15 text-[#7C3AED] flex items-center justify-center">
                  <Users className="w-8 h-8" />
                </div>
                <h2 className="text-xl font-bold">QYNTRA Connect</h2>
                <p className="text-sm text-[var(--text-secondary)] max-w-sm">
                  Message classmates, share notes/PDFs, record voice messages, and collaborate in study groups in real time.
                </p>

                {/* Inline Unique @username Creator Card */}
                <div className="w-full max-w-sm surface-card rounded-2xl p-4 space-y-2.5 text-left mt-2">
                  <div className="flex items-center justify-between">
                    <span className="text-xs font-bold text-[var(--text-primary)]">Your Unique @username</span>
                    {myHandle && (
                      <button
                        type="button"
                        onClick={() => navigator.clipboard.writeText(`@${myHandle}`).then(() => showToast(`Copied @${myHandle}`, "success"))}
                        className="inline-flex items-center gap-1 text-[11px] text-[#06B6D4] font-semibold hover:underline cursor-pointer"
                      >
                        <Copy className="w-3 h-3" /> Copy
                      </button>
                    )}
                  </div>
                  <div className="flex gap-2">
                    <div className="relative flex-1">
                      <span className="absolute left-3 top-2 text-sm font-mono text-[#06B6D4]">@</span>
                      <input
                        value={handleInput}
                        onChange={(e) => setHandleInput(e.target.value.toLowerCase().replace(/[^a-z0-9_]/g, "").slice(0, 24))}
                        placeholder="choose_username"
                        className="w-full pl-7 pr-3 py-1.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm font-mono focus:outline-none focus:border-[#7C3AED]"
                      />
                    </div>
                    <button
                      type="button"
                      disabled={savingHandle}
                      onClick={saveHandle}
                      className="px-3.5 py-1.5 rounded-xl bg-[#06B6D4] hover:bg-[#0891B2] text-white text-xs font-semibold disabled:opacity-50 cursor-pointer"
                    >
                      {savingHandle ? "Saving..." : "Save"}
                    </button>
                  </div>
                  <p className="text-[10px] text-[var(--text-secondary)]">
                    Share this @username with friends so they can search &amp; message you easily (3–24 chars: a-z, 0-9, _).
                  </p>
                </div>
                <div className="flex gap-2 pt-2">
                  <button
                    type="button"
                    onClick={() => {
                      setShowContacts(true);
                      loadContacts("");
                    }}
                    className="px-4 py-2 rounded-xl bg-[#7C3AED] text-white text-xs font-semibold cursor-pointer"
                  >
                    New Chat
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      setShowGroupModal(true);
                      loadContacts("");
                    }}
                    className="px-4 py-2 rounded-xl border border-[var(--border-color)] text-xs font-semibold cursor-pointer"
                  >
                    Create Study Group
                  </button>
                </div>
                <p className="text-[11px] text-[var(--text-secondary)] pt-4">
                  Voice &amp; Video Calls: <strong>Coming Soon</strong>
                </p>
              </div>
            ) : (
              <>
                {/* Chat Header */}
                <div className="px-4 py-3 border-b border-[var(--border-color)] bg-[var(--bg-secondary)] flex items-center justify-between gap-2">
                  <div className="flex items-center gap-3 min-w-0">
                    <button type="button" onClick={() => setActiveId(null)} className="md:hidden p-1.5 rounded-lg hover:bg-[var(--bg-elevated)]">
                      <ArrowLeft className="w-4 h-4" />
                    </button>
                    <div className="w-9 h-9 rounded-full bg-gradient-to-br from-[#7C3AED] to-[#06B6D4] text-white text-xs font-bold flex items-center justify-center shrink-0">
                      {activeConv.isGroup ? <Users className="w-4 h-4" /> : activeConv.title.slice(0, 2).toUpperCase()}
                    </div>
                    <div className="min-w-0">
                      <div className="font-semibold text-sm truncate">{activeConv.title}</div>
                      <div className="text-[11px] text-[var(--text-secondary)] truncate">
                        {typingMap[activeConv.id]
                          ? `${typingMap[activeConv.id]} is typing...`
                          : activeConv.isGroup
                          ? `${activeConv.participants.length} members`
                          : activeConv.peerIsOnline
                          ? "Online"
                          : formatLastSeen(activeConv.peerLastSeenAt)}
                      </div>
                    </div>
                  </div>
                  <div className="flex items-center gap-1">
                    <span className="hidden sm:inline-flex items-center gap-1 px-2 py-1 rounded-lg bg-[var(--bg-elevated)] text-[10px] text-[var(--text-secondary)]" title="Voice & Video Calls coming soon">
                      <Phone className="w-3 h-3" /> <Video className="w-3 h-3" /> Soon
                    </span>
                    <button type="button" onClick={() => updateState(activeConv.id, { isPinned: !activeConv.isPinned })} className="p-2 rounded-lg hover:bg-[var(--bg-elevated)] text-[var(--text-secondary)] cursor-pointer" title="Pin/Unpin">
                      <Pin className={`w-4 h-4 ${activeConv.isPinned ? "text-[#06B6D4]" : ""}`} />
                    </button>
                    <button type="button" onClick={() => updateState(activeConv.id, { isArchived: !activeConv.isArchived })} className="p-2 rounded-lg hover:bg-[var(--bg-elevated)] text-[var(--text-secondary)] cursor-pointer" title="Archive/Unarchive">
                      <Archive className="w-4 h-4" />
                    </button>
                    <button type="button" onClick={() => setShowInfo((s) => !s)} className="p-2 rounded-lg hover:bg-[var(--bg-elevated)] text-[var(--text-secondary)] cursor-pointer" title="Chat Info">
                      <Info className="w-4 h-4" />
                    </button>
                  </div>
                </div>

                {/* Messages Stream */}
                <div className="flex-1 overflow-y-auto px-4 py-4 space-y-2.5">
                  {loadingMsgs ? (
                    <LoadingSkeleton rows={3} />
                  ) : messages.length === 0 ? (
                    <div className="text-center text-xs text-[var(--text-secondary)] py-10">
                      Say hello to start your real-time conversation!
                    </div>
                  ) : (
                    messages.map((m) => {
                      const mine = m.senderId === user?.id;
                      return (
                        <div key={m.id} className={`group flex ${mine ? "justify-end" : "justify-start"}`}>
                          <div className={`relative max-w-[82%] sm:max-w-[68%] rounded-2xl px-3.5 py-2.5 text-sm shadow-sm ${
                            mine ? "bg-[#7C3AED] text-white rounded-br-sm" : "surface-card rounded-bl-sm"
                          }`}>
                            {activeConv.isGroup && !mine && (
                              <div className="text-[10px] font-bold text-[#06B6D4] mb-0.5">{m.senderName}</div>
                            )}
                            {m.isForwarded && <div className="text-[10px] italic opacity-75 mb-0.5">Forwarded</div>}
                            {m.replyTo && (
                              <div className="mb-1.5 pl-2 border-l-2 border-cyan-300 text-[11px] opacity-85 truncate">
                                <strong>{m.replyTo.senderName}:</strong> {m.replyTo.content}
                              </div>
                            )}

                            {/* Content by Type */}
                            {m.messageType === "image" && m.attachmentUrl && !m.isDeletedForEveryone && (
                              <img src={absUrl(m.attachmentUrl)} alt={m.attachmentName || "Image"} className="rounded-xl max-h-60 mb-1.5" />
                            )}
                            {m.messageType === "video" && m.attachmentUrl && !m.isDeletedForEveryone && (
                              <video src={absUrl(m.attachmentUrl)} controls className="rounded-xl max-h-60 mb-1.5 w-full" />
                            )}
                            {m.messageType === "audio" && m.attachmentUrl && !m.isDeletedForEveryone && (
                              <audio src={absUrl(m.attachmentUrl)} controls className="h-9 max-w-[240px] mb-1" />
                            )}
                            {m.messageType === "document" && m.attachmentUrl && !m.isDeletedForEveryone && (
                              <a href={absUrl(m.attachmentUrl)} target="_blank" rel="noreferrer" className="flex items-center gap-2 p-2 rounded-lg bg-black/15 text-xs hover:underline mb-1">
                                <FileText className="w-4 h-4 shrink-0" />
                                <span className="truncate">{m.attachmentName || "Document"}</span>
                              </a>
                            )}

                            <p className={`whitespace-pre-wrap break-words leading-relaxed ${m.isDeletedForEveryone ? "italic opacity-70" : ""}`}>
                              {m.content}
                            </p>

                            <div className="flex items-center justify-end gap-1.5 mt-1 text-[10px] opacity-75">
                              {m.isEdited && <span>edited</span>}
                              <span>{formatTime(m.createdAt)}</span>
                              {renderTicks(m)}
                            </div>

                            {/* Reactions */}
                            {Object.keys(m.reactions).length > 0 && (
                              <div className="flex flex-wrap gap-1 mt-1.5">
                                {Object.entries(m.reactions).map(([em, users]) => (
                                  <button
                                    key={em}
                                    type="button"
                                    onClick={() => toggleReact(m.id, em)}
                                    className="px-1.5 py-0.5 rounded-full bg-black/20 text-[10px] cursor-pointer"
                                  >
                                    {em} {users.length}
                                  </button>
                                ))}
                              </div>
                            )}

                            {/* Quick Hover Actions */}
                            {!m.isDeletedForEveryone && (
                              <div className={`hidden group-hover:flex items-center gap-0.5 absolute -top-3 ${mine ? "right-2" : "left-2"} px-1.5 py-0.5 rounded-full surface-card shadow-md text-[var(--text-secondary)]`}>
                                <button type="button" onClick={() => toggleReact(m.id, "👍")} className="p-0.5 hover:text-[#06B6D4] cursor-pointer" title="React">👍</button>
                                <button type="button" onClick={() => setReplyTo(m)} className="p-1 hover:text-[#06B6D4] cursor-pointer" title="Reply"><Reply className="w-3 h-3" /></button>
                                <button type="button" onClick={() => setForwardMsg(m)} className="p-1 hover:text-[#06B6D4] cursor-pointer" title="Forward"><Forward className="w-3 h-3" /></button>
                                <button type="button" onClick={() => navigator.clipboard.writeText(m.content).then(() => showToast("Copied", "success"))} className="p-1 hover:text-[#06B6D4] cursor-pointer" title="Copy"><Copy className="w-3 h-3" /></button>
                                {mine && m.messageType === "text" && (
                                  <button type="button" onClick={() => { setEditingMsg(m); setText(m.content); }} className="p-1 hover:text-amber-400 cursor-pointer" title="Edit"><Edit3 className="w-3 h-3" /></button>
                                )}
                                {mine && (
                                  <button type="button" onClick={() => deleteMessage(m.id)} className="p-1 hover:text-red-400 cursor-pointer" title="Delete"><Trash2 className="w-3 h-3" /></button>
                                )}
                              </div>
                            )}
                          </div>
                        </div>
                      );
                    })
                  )}
                  <div ref={bottomRef} />
                </div>

                {/* Reply / Edit Bar */}
                {(replyTo || editingMsg) && (
                  <div className="px-4 py-2 border-t border-[var(--border-color)] bg-[var(--bg-elevated)] flex items-center justify-between text-xs">
                    <span className="truncate">
                      {editingMsg ? "Editing message: " : `Replying to ${replyTo?.senderName}: `}
                      <strong>{editingMsg?.content || replyTo?.content}</strong>
                    </span>
                    <button type="button" onClick={() => { setReplyTo(null); setEditingMsg(null); setText(""); }} className="p-1 cursor-pointer">
                      <X className="w-3.5 h-3.5" />
                    </button>
                  </div>
                )}

                {/* Composer */}
                <div className="relative p-3 border-t border-[var(--border-color)] bg-[var(--bg-secondary)]">
                  {showEmojiPicker && (
                    <div className="absolute bottom-16 left-3 p-2 rounded-xl surface-card shadow-lg flex gap-1.5 z-20">
                      {EMOJIS.map((em) => (
                        <button key={em} type="button" onClick={() => setText((prev) => prev + em)} className="text-lg hover:scale-110 transition-transform cursor-pointer">
                          {em}
                        </button>
                      ))}
                    </div>
                  )}

                  {activeConv.isBlocked ? (
                    <div className="text-center text-xs text-red-400 py-2">Messaging is blocked for this conversation.</div>
                  ) : (
                    <div className="flex items-end gap-2">
                      <button type="button" onClick={() => setShowEmojiPicker((s) => !s)} className="p-2.5 rounded-xl border border-[var(--border-color)] text-[var(--text-secondary)] hover:text-[#F59E0B] cursor-pointer">
                        <Smile className="w-4 h-4" />
                      </button>
                      <input
                        ref={fileInputRef}
                        type="file"
                        className="hidden"
                        onChange={(e) => {
                          const f = e.target.files?.[0];
                          if (f) void handleFileUpload(f);
                          e.target.value = "";
                        }}
                      />
                      <button type="button" onClick={() => fileInputRef.current?.click()} className="p-2.5 rounded-xl border border-[var(--border-color)] text-[var(--text-secondary)] hover:text-[#06B6D4] cursor-pointer" title="Attach image, video, PDF or doc (max 10MB)">
                        <Paperclip className="w-4 h-4" />
                      </button>
                      <button
                        type="button"
                        onClick={toggleVoiceNote}
                        className={`p-2.5 rounded-xl border cursor-pointer ${recording ? "border-red-500 bg-red-500/20 text-red-400" : "border-[var(--border-color)] text-[var(--text-secondary)] hover:text-[#10B981]"}`}
                        title={recording ? "Stop & send voice note" : "Record voice message"}
                      >
                        {recording ? <Square className="w-4 h-4" /> : <Mic className="w-4 h-4" />}
                      </button>
                      <textarea
                        rows={1}
                        value={text}
                        onChange={(e) => handleTyping(e.target.value)}
                        onKeyDown={(e) => {
                          if (e.key === "Enter" && !e.shiftKey) {
                            e.preventDefault();
                            sendMessage();
                          }
                        }}
                        placeholder={recording ? "Recording voice note... tap Stop to send" : "Type a message..."}
                        className="flex-1 min-w-0 resize-none max-h-28 px-3.5 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm focus:outline-none focus:border-[#7C3AED]"
                      />
                      <button
                        type="button"
                        disabled={sending || !text.trim()}
                        onClick={sendMessage}
                        className="p-2.5 rounded-xl bg-[#7C3AED] hover:bg-[#6D28D9] text-white disabled:opacity-40 cursor-pointer"
                      >
                        <Send className="w-4 h-4" />
                      </button>
                    </div>
                  )}
                </div>
              </>
            )}
          </main>

          {/* RIGHT PANEL: Profile / Group Info */}
          {activeConv && showInfo && (
            <aside className="hidden lg:flex flex-col w-72 border-l border-[var(--border-color)] bg-[var(--bg-secondary)] p-4 space-y-4 overflow-y-auto">
              <div className="flex items-center justify-between">
                <h3 className="font-bold text-sm">{activeConv.isGroup ? "Group Info" : "Contact Info"}</h3>
                <button type="button" onClick={() => setShowInfo(false)} className="p-1 cursor-pointer"><X className="w-4 h-4" /></button>
              </div>
              <div className="text-center space-y-1.5 pb-3 border-b border-[var(--border-color)]">
                <div className="w-16 h-16 mx-auto rounded-full bg-gradient-to-br from-[#7C3AED] to-[#06B6D4] text-white text-xl font-bold flex items-center justify-center">
                  {activeConv.isGroup ? <Users className="w-7 h-7" /> : activeConv.title.slice(0, 2).toUpperCase()}
                </div>
                <div className="font-bold">{activeConv.title}</div>
                {activeConv.description && <p className="text-xs text-[var(--text-secondary)]">{activeConv.description}</p>}
              </div>

              {activeConv.isGroup && (
                <div className="space-y-2">
                  <div className="text-[11px] font-bold uppercase text-[var(--text-secondary)]">Members ({activeConv.participants.length})</div>
                  {activeConv.participants.map((p) => (
                    <div key={p.userId} className="flex items-center justify-between text-xs p-2 rounded-lg bg-[var(--bg-elevated)]">
                      <div>
                        <div className="font-medium">{p.displayName}</div>
                        <div className="text-[10px] text-[var(--text-secondary)]">{p.handle} • {p.role}</div>
                      </div>
                      {activeConv.myRole === "Admin" && p.userId !== user?.id && (
                        <button
                          type="button"
                          onClick={async () => {
                            await apiFetch(`/api/connect/conversations/${activeConv.id}/members/${p.userId}`, { method: "DELETE" });
                            loadConversations();
                          }}
                          className="text-red-400 text-[10px] cursor-pointer"
                        >
                          Remove
                        </button>
                      )}
                    </div>
                  ))}
                </div>
              )}

              <div className="space-y-2 pt-2 border-t border-[var(--border-color)]">
                {!activeConv.isGroup && activeConv.peerUserId && (
                  <>
                    <button
                      type="button"
                      onClick={async () => {
                        await apiFetch(`/api/connect/block/${activeConv.peerUserId}`, { method: activeConv.isBlocked ? "DELETE" : "POST" });
                        showToast(activeConv.isBlocked ? "User unblocked" : "User blocked", "info");
                        loadConversations();
                      }}
                      className="w-full inline-flex items-center gap-2 px-3 py-2 rounded-xl text-xs font-medium bg-[var(--bg-elevated)] text-red-400 cursor-pointer"
                    >
                      <Ban className="w-3.5 h-3.5" /> {activeConv.isBlocked ? "Unblock User" : "Block User"}
                    </button>
                    <button
                      type="button"
                      onClick={async () => {
                        await apiFetch("/api/connect/report", {
                          method: "POST",
                          body: JSON.stringify({ reportedUserId: activeConv.peerUserId, conversationId: activeConv.id, reason: "Reported from chat info panel" }),
                        });
                        showToast("Report submitted.", "success");
                      }}
                      className="w-full inline-flex items-center gap-2 px-3 py-2 rounded-xl text-xs font-medium bg-[var(--bg-elevated)] text-amber-400 cursor-pointer"
                    >
                      <Flag className="w-3.5 h-3.5" /> Report User
                    </button>
                  </>
                )}
                <button
                  type="button"
                  onClick={() => setDeleteConvId(activeConv.id)}
                  className="w-full inline-flex items-center gap-2 px-3 py-2 rounded-xl text-xs font-medium bg-red-500/10 text-red-400 cursor-pointer"
                >
                  <Trash2 className="w-3.5 h-3.5" /> {activeConv.isGroup ? "Leave Group" : "Delete Chat"}
                </button>
              </div>
            </aside>
          )}
        </div>
      )}

      {/* Search Contacts Modal */}
      {showContacts && (
        <div className="fixed inset-0 z-50 bg-black/60 flex items-center justify-center p-4">
          <div className="surface-card rounded-2xl w-full max-w-md p-5 space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="font-bold">Start a New Chat</h3>
              <button type="button" onClick={() => setShowContacts(false)} className="cursor-pointer"><X className="w-4 h-4" /></button>
            </div>
            <input
              value={contactSearch}
              onChange={(e) => {
                setContactSearch(e.target.value);
                void loadContacts(e.target.value);
              }}
              placeholder="Search by @username, name, or skill..."
              className="w-full px-3.5 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm"
            />
            <div className="max-h-72 overflow-y-auto space-y-1.5">
              {contacts.length === 0 ? (
                <p className="text-xs text-[var(--text-secondary)] text-center py-6">No matching registered users found.</p>
              ) : (
                contacts.map((c) => (
                  <button
                    key={c.id}
                    type="button"
                    onClick={() => startDirectChat(c.id)}
                    className="w-full p-2.5 rounded-xl hover:bg-[var(--bg-elevated)] flex items-center justify-between text-left cursor-pointer"
                  >
                    <div>
                      <div className="font-semibold text-sm">{c.displayName}</div>
                      <div className="text-xs text-[#06B6D4] font-mono">{c.handle}{c.targetRole ? <span className="text-[var(--text-secondary)] font-sans"> • {c.targetRole}</span> : null}</div>
                    </div>
                    <UserPlus className="w-4 h-4 text-[#06B6D4]" />
                  </button>
                ))
              )}
            </div>
          </div>
        </div>
      )}

      {/* Create Study Group Modal */}
      {showGroupModal && (
        <div className="fixed inset-0 z-50 bg-black/60 flex items-center justify-center p-4">
          <form onSubmit={createGroup} className="surface-card rounded-2xl w-full max-w-md p-5 space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="font-bold">Create Study Group</h3>
              <button type="button" onClick={() => setShowGroupModal(false)} className="cursor-pointer"><X className="w-4 h-4" /></button>
            </div>
            <input required value={groupName} onChange={(e) => setGroupName(e.target.value)} placeholder="Group Name (e.g. DSA Prep Squad)" className="w-full px-3.5 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            <input value={groupDesc} onChange={(e) => setGroupDesc(e.target.value)} placeholder="Short description (optional)" className="w-full px-3.5 py-2.5 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm" />
            <div className="max-h-44 overflow-y-auto space-y-1">
              {contacts.map((c) => (
                <label key={c.id} className="flex items-center gap-2 p-2 rounded-lg hover:bg-[var(--bg-elevated)] text-xs cursor-pointer">
                  <input
                    type="checkbox"
                    checked={groupMembers.includes(c.id)}
                    onChange={(e) =>
                      setGroupMembers((prev) => (e.target.checked ? [...prev, c.id] : prev.filter((id) => id !== c.id)))
                    }
                  />
                  <span>{c.displayName} ({c.handle})</span>
                </label>
              ))}
            </div>
            <button type="submit" className="w-full py-2.5 rounded-xl bg-[#7C3AED] text-white text-sm font-semibold cursor-pointer">
              Create Group
            </button>
          </form>
        </div>
      )}

      {/* Username & Privacy Modal */}
      {showPrivacy && (
        <div className="fixed inset-0 z-50 bg-black/60 flex items-center justify-center p-4">
          <div className="surface-card rounded-2xl w-full max-w-sm p-5 space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="font-bold">Username &amp; Privacy</h3>
              <button type="button" onClick={() => setShowPrivacy(false)} className="cursor-pointer"><X className="w-4 h-4" /></button>
            </div>
            <div className="space-y-2 pb-3 border-b border-[var(--border-color)]">
              <label className="block text-xs font-semibold text-[var(--text-secondary)]">Your Unique @username</label>
              <div className="flex gap-2">
                <div className="relative flex-1">
                  <span className="absolute left-3 top-2.5 text-sm font-mono text-[#06B6D4]">@</span>
                  <input
                    value={handleInput}
                    onChange={(e) => setHandleInput(e.target.value.toLowerCase().replace(/[^a-z0-9_]/g, "").slice(0, 24))}
                    placeholder="your_username"
                    className="w-full pl-7 pr-3 py-2 rounded-xl bg-[var(--bg-primary)] border border-[var(--border-color)] text-sm font-mono focus:outline-none focus:border-[#7C3AED]"
                  />
                </div>
                <button
                  type="button"
                  disabled={savingHandle}
                  onClick={saveHandle}
                  className="px-3.5 py-2 rounded-xl bg-[#06B6D4] text-white text-xs font-semibold disabled:opacity-50 cursor-pointer"
                >
                  {savingHandle ? "..." : "Save"}
                </button>
              </div>
              <div className="flex items-center justify-between text-[11px] text-[var(--text-secondary)]">
                <span>Letters, numbers &amp; _ (3–24 chars)</span>
                {myHandle && (
                  <button
                    type="button"
                    onClick={() => navigator.clipboard.writeText(`@${myHandle}`).then(() => showToast(`Copied @${myHandle}`, "success"))}
                    className="text-[#06B6D4] font-semibold hover:underline cursor-pointer"
                  >
                    Copy
                  </button>
                )}
              </div>
            </div>
            <label className="flex items-center justify-between text-sm cursor-pointer">
              <span>Show Online Status</span>
              <input type="checkbox" checked={privacy.showOnlineStatus} onChange={(e) => setPrivacy((p) => ({ ...p, showOnlineStatus: e.target.checked }))} />
            </label>
            <label className="flex items-center justify-between text-sm cursor-pointer">
              <span>Show Last Seen</span>
              <input type="checkbox" checked={privacy.showLastSeen} onChange={(e) => setPrivacy((p) => ({ ...p, showLastSeen: e.target.checked }))} />
            </label>
            <button type="button" onClick={savePrivacy} className="w-full py-2.5 rounded-xl bg-[#7C3AED] text-white text-sm font-semibold cursor-pointer">
              Save Privacy
            </button>
          </div>
        </div>
      )}

      {/* Forward Modal */}
      {forwardMsg && (
        <div className="fixed inset-0 z-50 bg-black/60 flex items-center justify-center p-4">
          <div className="surface-card rounded-2xl w-full max-w-sm p-5 space-y-3">
            <div className="flex items-center justify-between">
              <h3 className="font-bold text-sm">Forward Message To</h3>
              <button type="button" onClick={() => setForwardMsg(null)} className="cursor-pointer"><X className="w-4 h-4" /></button>
            </div>
            <div className="max-h-60 overflow-y-auto space-y-1.5">
              {conversations.map((c) => (
                <button key={c.id} type="button" onClick={() => forwardToConversation(c.id)} className="w-full p-2.5 rounded-xl hover:bg-[var(--bg-elevated)] text-left text-sm cursor-pointer">
                  {c.title}
                </button>
              ))}
            </div>
          </div>
        </div>
      )}

      <ConfirmDialog
        open={Boolean(deleteConvId)}
        title="Confirm Action"
        message="Remove this conversation from your chat list?"
        confirmLabel="Confirm"
        onCancel={() => setDeleteConvId(null)}
        onConfirm={async () => {
          if (!deleteConvId) return;
          await apiFetch(`/api/connect/conversations/${deleteConvId}`, { method: "DELETE" });
          setDeleteConvId(null);
          setActiveId(null);
          loadConversations();
        }}
      />
    </DashboardShell>
  );
}
