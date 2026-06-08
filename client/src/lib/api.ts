import type {
  AuthResponse,
  CurrentStatus,
  DailySummary,
  TimeEntry,
} from "@/types";

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5064";

let authToken: string | null = null;
let onUnauthorized: (() => void) | null = null;

export function setAuthToken(token: string | null) {
  authToken = token;
}

export function setUnauthorizedHandler(handler: (() => void) | null) {
  onUnauthorized = handler;
}

/** Error carrying the HTTP status and a human-readable message (from ProblemDetails when present). */
export class ApiError extends Error {
  constructor(public status: number, message: string) {
    super(message);
    this.name = "ApiError";
  }
}

interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
}

async function request<T>(method: string, path: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${BASE_URL}${path}`, {
      method,
      headers: {
        "Content-Type": "application/json",
        ...(authToken ? { Authorization: `Bearer ${authToken}` } : {}),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch {
    // Network-level failure (server down, CORS, DNS, etc.)
    throw new ApiError(0, "Cannot reach the server. Is the API running?");
  }

  if (response.status === 401) {
    onUnauthorized?.();
    throw new ApiError(401, "Your session has expired. Please sign in again.");
  }

  if (!response.ok) {
    let message = `Request failed (${response.status}).`;
    try {
      const problem = (await response.json()) as ProblemDetails;
      message = problem.detail || problem.title || message;
    } catch {
      /* non-JSON error body — keep the default message */
    }
    throw new ApiError(response.status, message);
  }

  if (response.status === 204) return undefined as T;

  const text = await response.text();
  return (text ? JSON.parse(text) : undefined) as T;
}

function query(params: Record<string, string | undefined>): string {
  const qs = Object.entries(params)
    .filter(([, v]) => v !== undefined && v !== "")
    .map(([k, v]) => `${k}=${encodeURIComponent(v as string)}`)
    .join("&");
  return qs ? `?${qs}` : "";
}

export const api = {
  register: (email: string, fullName: string, password: string) =>
    request<AuthResponse>("POST", "/api/auth/register", { email, fullName, password }),

  login: (email: string, password: string) =>
    request<AuthResponse>("POST", "/api/auth/login", { email, password }),

  clockIn: () => request<TimeEntry>("POST", "/api/attendance/clock-in"),

  clockOut: () => request<TimeEntry>("POST", "/api/attendance/clock-out"),

  status: () => request<CurrentStatus>("GET", "/api/attendance/status"),

  history: (fromUtc?: string, toUtc?: string) =>
    request<TimeEntry[]>("GET", `/api/attendance/history${query({ from: fromUtc, to: toUtc })}`),

  summary: (fromUtc?: string, toUtc?: string) =>
    request<DailySummary[]>("GET", `/api/attendance/summary${query({ from: fromUtc, to: toUtc })}`),
};
