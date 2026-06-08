import { useCallback, useEffect, useState } from "react";
import { LogIn, LogOut, Timer, CalendarDays, Activity } from "lucide-react";
import { api, ApiError } from "@/lib/api";
import type { CurrentStatus } from "@/types";
import { useAuth } from "@/auth/AuthContext";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Alert } from "@/components/Alert";
import { Spinner } from "@/components/Spinner";
import { SourceBadge } from "@/components/SourceBadge";
import { elapsedSince, formatDateTime, formatHours } from "@/lib/format";

function startOfTodayUtcIso(): string {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), now.getDate(), 0, 0, 0).toISOString();
}

export function DashboardPage() {
  const { user } = useAuth();
  const [status, setStatus] = useState<CurrentStatus | null>(null);
  const [todayHours, setTodayHours] = useState<number | null>(null);
  const [loading, setLoading] = useState(true);
  const [acting, setActing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [now, setNow] = useState(() => Date.now());

  const refresh = useCallback(async () => {
    setError(null);
    try {
      const [statusRes, summaryRes] = await Promise.all([
        api.status(),
        api.summary(startOfTodayUtcIso()),
      ]);
      setStatus(statusRes);
      setTodayHours(summaryRes.reduce((sum, d) => sum + d.totalHours, 0));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Failed to load your status.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void refresh();
  }, [refresh]);

  // Live ticking timer while clocked in.
  useEffect(() => {
    if (!status?.isClockedIn) return;
    const id = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(id);
  }, [status?.isClockedIn]);

  const handleClock = async (action: "in" | "out") => {
    setActing(true);
    setError(null);
    try {
      await (action === "in" ? api.clockIn() : api.clockOut());
      await refresh();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "The action could not be completed.");
    } finally {
      setActing(false);
    }
  };

  if (loading) {
    return (
      <div className="grid place-items-center py-24 text-muted-foreground">
        <Spinner className="size-8" />
      </div>
    );
  }

  const isClockedIn = status?.isClockedIn ?? false;
  const openEntry = status?.openEntry ?? null;

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <div>
        <h1 className="text-2xl font-bold tracking-tight">
          Hi, {user?.fullName?.split(" ")[0] ?? "there"} 👋
        </h1>
        <p className="text-muted-foreground">
          {isClockedIn ? "You're currently on the clock." : "You're clocked out."}
        </p>
      </div>

      {error && <Alert>{error}</Alert>}

      {/* Primary clock card */}
      <Card className="overflow-hidden">
        <CardContent className="flex flex-col items-center gap-6 p-8 text-center">
          <div
            className={`grid size-20 place-items-center rounded-full ${
              isClockedIn ? "bg-success/15 text-success" : "bg-secondary text-muted-foreground"
            }`}
          >
            {isClockedIn ? <Timer className="size-9" /> : <Activity className="size-9" />}
          </div>

          {isClockedIn && openEntry ? (
            <div className="space-y-1">
              <div className="font-mono text-5xl font-bold tabular-nums tracking-tight">
                {elapsedSince(openEntry.clockInUtc, now)}
              </div>
              <p className="text-sm text-muted-foreground">
                Clocked in at {formatDateTime(openEntry.clockInUtc)}
              </p>
              <div className="flex justify-center pt-1">
                <SourceBadge source={openEntry.clockInSource} />
              </div>
            </div>
          ) : (
            <div className="space-y-1">
              <div className="text-5xl font-bold tracking-tight">Ready</div>
              <p className="text-sm text-muted-foreground">Clock in to start your shift.</p>
            </div>
          )}

          {isClockedIn ? (
            <Button
              size="xl"
              variant="destructive"
              className="w-full max-w-xs"
              disabled={acting}
              onClick={() => handleClock("out")}
            >
              {acting ? <Spinner className="size-5" /> : <LogOut className="size-5" />}
              Clock out
            </Button>
          ) : (
            <Button
              size="xl"
              className="w-full max-w-xs"
              disabled={acting}
              onClick={() => handleClock("in")}
            >
              {acting ? <Spinner className="size-5" /> : <LogIn className="size-5" />}
              Clock in
            </Button>
          )}
        </CardContent>
      </Card>

      {/* Stat cards */}
      <div className="grid gap-4 sm:grid-cols-2">
        <Card>
          <CardHeader className="flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">Today</CardTitle>
            <CalendarDays className="size-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-3xl font-bold">
              {todayHours == null ? "—" : formatHours(todayHours)}
            </div>
            <p className="text-xs text-muted-foreground">Completed hours logged today</p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium text-muted-foreground">Status</CardTitle>
            <Activity className="size-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-3xl font-bold">
              {isClockedIn ? "On the clock" : "Off the clock"}
            </div>
            <p className="text-xs text-muted-foreground">
              {isClockedIn ? "Live shift in progress" : "No active shift"}
            </p>
          </CardContent>
        </Card>
      </div>
    </div>
  );
}
