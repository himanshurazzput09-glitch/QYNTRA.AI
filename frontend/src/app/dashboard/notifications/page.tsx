"use client";

import React, { useEffect, useState } from "react";
import { DashboardShell } from "@/components/DashboardShell";
import { EmptyState, LoadingSkeleton } from "@/components/UIHelpers";
import { apiFetch } from "@/lib/api";
import { useToast } from "@/context/Providers";
import { Check, Trash2 } from "lucide-react";

interface NotificationItem {
  id: string;
  type: string;
  title: string;
  message: string;
  isRead: boolean;
  createdAt: string;
}

export default function NotificationsPage() {
  const { showToast } = useToast();
  const [items, setItems] = useState<NotificationItem[]>([]);
  const [loading, setLoading] = useState(true);

  const load = () => {
    apiFetch<NotificationItem[]>("/api/notifications")
      .then(setItems)
      .catch((e) => showToast(e.message, "error"))
      .finally(() => setLoading(false));
  };

  useEffect(() => { load(); }, []);

  const markAllRead = async () => {
    await apiFetch("/api/notifications/read-all", { method: "POST" });
    showToast("All notifications marked as read.", "success");
    load();
  };

  const markRead = async (id: string) => {
    await apiFetch(`/api/notifications/${id}/read`, { method: "PATCH" });
    load();
  };

  const remove = async (id: string) => {
    await apiFetch(`/api/notifications/${id}`, { method: "DELETE" });
    load();
  };

  return (
    <DashboardShell>
      <div className="space-y-6 max-w-3xl">
        <div className="flex items-center justify-between">
          <h1 className="text-2xl font-bold">Notifications</h1>
          {items.some((i) => !i.isRead) && (
            <button onClick={markAllRead} className="px-4 py-2 rounded-xl border border-[var(--border-color)] text-xs font-semibold hover:bg-[var(--bg-elevated)]">
              Mark All as Read
            </button>
          )}
        </div>

        {loading ? (
          <LoadingSkeleton rows={3} />
        ) : items.length === 0 ? (
          <EmptyState title="No Notifications" description="You are all caught up." />
        ) : (
          <div className="space-y-3">
            {items.map((n) => (
              <div key={n.id} className={`surface-card rounded-2xl p-4 flex items-start justify-between gap-4 ${!n.isRead ? "border-[#7C3AED]/40" : "opacity-80"}`}>
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-semibold text-sm">{n.title}</span>
                    {!n.isRead && <span className="w-2 h-2 rounded-full bg-[#06B6D4]" />}
                  </div>
                  <p className="text-xs text-[var(--text-secondary)] mt-1">{n.message}</p>
                  <span className="text-[11px] text-[var(--text-secondary)] mt-2 block">{new Date(n.createdAt).toLocaleString()}</span>
                </div>
                <div className="flex gap-2 shrink-0">
                  {!n.isRead && (
                    <button onClick={() => markRead(n.id)} title="Mark read" className="p-1.5 rounded-lg border border-[var(--border-color)] hover:text-[#10B981]">
                      <Check className="w-4 h-4" />
                    </button>
                  )}
                  <button onClick={() => remove(n.id)} title="Delete" className="p-1.5 rounded-lg border border-[var(--border-color)] hover:text-red-400">
                    <Trash2 className="w-4 h-4" />
                  </button>
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </DashboardShell>
  );
}
