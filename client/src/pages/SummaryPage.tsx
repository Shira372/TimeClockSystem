import { useCallback, useEffect, useMemo, useState } from "react";
import { BarChart3, Info, Sigma } from "lucide-react";
import { api, ApiError } from "@/lib/api";
import type { DailySummary } from "@/types";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Alert } from "@/components/Alert";
import { Spinner } from "@/components/Spinner";
import { DateRangeFilter } from "@/components/DateRangeFilter";
import { formatDate, formatHours } from "@/lib/format";
import { daysAgo, endOfDayIso, startOfDayIso, today } from "@/lib/dateRange";

export function SummaryPage() {
  const [from, setFrom] = useState(() => daysAgo(14));
  const [to, setTo] = useState(() => today());
  const [days, setDays] = useState<DailySummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setDays(await api.summary(startOfDayIso(from), endOfDayIso(to)));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Failed to load the summary.");
    } finally {
      setLoading(false);
    }
  }, [from, to]);

  useEffect(() => {
    void load();
  }, [load]);

  const { maxHours, totalHours } = useMemo(() => {
    const max = days.reduce((m, d) => Math.max(m, d.totalHours), 0);
    const total = days.reduce((s, d) => s + d.totalHours, 0);
    return { maxHours: max, totalHours: total };
  }, [days]);

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <div>
        <h1 className="text-2xl font-bold tracking-tight">Daily summary</h1>
        <p className="text-muted-foreground">Hours worked per day across the selected range.</p>
      </div>

      <Alert variant="success" className="border-border/60 bg-secondary/40 text-foreground">
        <span>
          <Info className="mr-1 inline size-4 align-text-bottom" />
          Shifts that cross midnight are split at the day boundary, so each day shows only the
          hours actually worked within it.
        </span>
      </Alert>

      <Card>
        <CardHeader>
          <div className="flex flex-wrap items-center justify-between gap-4">
            <CardTitle className="flex items-center gap-2">
              <BarChart3 className="size-5" /> Hours by day
            </CardTitle>
            <div className="flex items-center gap-2 rounded-md bg-secondary/60 px-3 py-1.5 text-sm font-medium">
              <Sigma className="size-4 text-muted-foreground" />
              Total: {formatHours(totalHours)}
            </div>
          </div>
          <DateRangeFilter from={from} to={to} onFromChange={setFrom} onToChange={setTo} />
        </CardHeader>
        <CardContent>
          {error && <Alert className="mb-4">{error}</Alert>}

          {loading ? (
            <div className="grid place-items-center py-16 text-muted-foreground">
              <Spinner className="size-7" />
            </div>
          ) : days.length === 0 ? (
            <div className="py-16 text-center text-muted-foreground">
              No completed shifts in this range.
            </div>
          ) : (
            <div className="space-y-3">
              {days.map((d) => (
                <div key={d.date} className="flex items-center gap-3">
                  <div className="w-24 shrink-0 text-sm text-muted-foreground">
                    {formatDate(d.date)}
                  </div>
                  <div className="relative h-8 flex-1 overflow-hidden rounded-md bg-secondary/50">
                    <div
                      className="flex h-full items-center rounded-md bg-primary/80 px-2 transition-all"
                      style={{
                        width: `${maxHours > 0 ? Math.max((d.totalHours / maxHours) * 100, 6) : 0}%`,
                      }}
                    >
                      <span className="text-xs font-semibold text-primary-foreground">
                        {formatHours(d.totalHours)}
                      </span>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
