import { useCallback, useEffect, useState } from "react";
import { History } from "lucide-react";
import { api, ApiError } from "@/lib/api";
import type { TimeEntry } from "@/types";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { Badge } from "@/components/ui/badge";
import { Alert } from "@/components/Alert";
import { Spinner } from "@/components/Spinner";
import { SourceBadge } from "@/components/SourceBadge";
import { DateRangeFilter } from "@/components/DateRangeFilter";
import { formatDateTime, formatDuration } from "@/lib/format";
import { daysAgo, endOfDayIso, startOfDayIso, today } from "@/lib/dateRange";

export function HistoryPage() {
  const [from, setFrom] = useState(() => daysAgo(7));
  const [to, setTo] = useState(() => today());
  const [entries, setEntries] = useState<TimeEntry[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setEntries(await api.history(startOfDayIso(from), endOfDayIso(to)));
    } catch (err) {
      setError(err instanceof ApiError ? err.message : "Failed to load history.");
    } finally {
      setLoading(false);
    }
  }, [from, to]);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <div className="mx-auto max-w-4xl space-y-6">
      <div>
        <h1 className="text-2xl font-bold tracking-tight">Attendance history</h1>
        <p className="text-muted-foreground">Every clock-in and clock-out, newest first.</p>
      </div>

      <Card>
        <CardHeader>
          <CardTitle className="flex items-center gap-2">
            <History className="size-5" /> Entries
          </CardTitle>
          <DateRangeFilter from={from} to={to} onFromChange={setFrom} onToChange={setTo} />
        </CardHeader>
        <CardContent>
          {error && <Alert className="mb-4">{error}</Alert>}

          {loading ? (
            <div className="grid place-items-center py-16 text-muted-foreground">
              <Spinner className="size-7" />
            </div>
          ) : entries.length === 0 ? (
            <div className="py-16 text-center text-muted-foreground">
              No entries in this range.
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Clock in</TableHead>
                  <TableHead>Clock out</TableHead>
                  <TableHead>Duration</TableHead>
                  <TableHead>Source</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {entries.map((e) => (
                  <TableRow key={e.id}>
                    <TableCell className="font-medium">{formatDateTime(e.clockInUtc)}</TableCell>
                    <TableCell>
                      {e.clockOutUtc ? (
                        formatDateTime(e.clockOutUtc)
                      ) : (
                        <Badge variant="success">In progress</Badge>
                      )}
                    </TableCell>
                    <TableCell className="tabular-nums">
                      {formatDuration(e.durationSeconds)}
                    </TableCell>
                    <TableCell>
                      <div className="flex flex-wrap gap-1.5">
                        <SourceBadge source={e.clockInSource} />
                        {e.clockOutUtc && <SourceBadge source={e.clockOutSource} />}
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
