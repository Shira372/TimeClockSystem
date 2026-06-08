export type TimeSource = "External" | "Fallback";

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  email: string;
  fullName: string;
  roles: string[];
}

export interface TimeEntry {
  id: string;
  clockInUtc: string;
  clockInSource: TimeSource;
  clockOutUtc: string | null;
  clockOutSource: TimeSource | null;
  isOpen: boolean;
  durationSeconds: number | null;
}

export interface CurrentStatus {
  isClockedIn: boolean;
  openEntry: TimeEntry | null;
}

export interface DailySummary {
  date: string; // yyyy-MM-dd
  totalHours: number;
}
