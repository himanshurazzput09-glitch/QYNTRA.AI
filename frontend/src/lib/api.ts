export const API_BASE = process.env.NEXT_PUBLIC_API_URL || "http://localhost:5055";

export interface ApiError {
  status: number;
  title: string;
  message: string;
}

function getTokens() {
  if (typeof window === "undefined") return { accessToken: null, refreshToken: null };
  return {
    accessToken: localStorage.getItem("qyntra_access_token"),
    refreshToken: localStorage.getItem("qyntra_refresh_token"),
  };
}

export function setTokens(accessToken: string, refreshToken: string) {
  if (typeof window === "undefined") return;
  localStorage.setItem("qyntra_access_token", accessToken);
  localStorage.setItem("qyntra_refresh_token", refreshToken);
}

export function clearTokens() {
  if (typeof window === "undefined") return;
  localStorage.removeItem("qyntra_access_token");
  localStorage.removeItem("qyntra_refresh_token");
  localStorage.removeItem("qyntra_user");
}

async function tryRefresh(): Promise<string | null> {
  const { refreshToken } = getTokens();
  if (!refreshToken) return null;
  try {
    const res = await fetch(`${API_BASE}/api/auth/refresh`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ refreshToken }),
    });
    if (!res.ok) {
      clearTokens();
      return null;
    }
    const data = await res.json();
    setTokens(data.accessToken, data.refreshToken);
    localStorage.setItem("qyntra_user", JSON.stringify(data.user));
    return data.accessToken;
  } catch {
    return null;
  }
}

export async function apiFetch<T>(
  path: string,
  options: RequestInit = {},
  retry = true
): Promise<T> {
  const { accessToken } = getTokens();
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...(options.headers as Record<string, string> | undefined),
  };
  if (accessToken) {
    headers["Authorization"] = `Bearer ${accessToken}`;
  }

  const res = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
  });

  if (res.status === 401 && retry) {
    const newToken = await tryRefresh();
    if (newToken) {
      return apiFetch<T>(path, options, false);
    }
  }

  if (!res.ok) {
    if (res.status === 401) {
      throw new Error("Session expired. Please sign in again.");
    }
    if (res.status === 429) {
      throw new Error("Too many requests. Please wait a few seconds and try again.");
    }
    let errBody: Partial<ApiError> = {};
    try {
      errBody = await res.json();
    } catch {
      const msg =
        res.status >= 500
          ? `Server is temporarily unavailable (HTTP ${res.status}). Please try again in a few seconds.`
          : res.statusText || `Request failed (HTTP ${res.status})`;
      errBody = { message: msg };
    }
    throw new Error(errBody.message || errBody.title || `Request failed (HTTP ${res.status})`);
  }

  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

export async function apiDownload(path: string, filename: string, retry = true): Promise<void> {
  const { accessToken } = getTokens();
  const res = await fetch(`${API_BASE}${path}`, {
    headers: accessToken ? { Authorization: `Bearer ${accessToken}` } : {},
  });
  if (res.status === 401 && retry) {
    const newToken = await tryRefresh();
    if (newToken) {
      return apiDownload(path, filename, false);
    }
  }
  if (!res.ok) throw new Error(`Failed to download file (HTTP ${res.status})`);
  const blob = await res.blob();
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url;
  a.download = filename;
  document.body.appendChild(a);
  a.click();
  a.remove();
  URL.revokeObjectURL(url);
}
