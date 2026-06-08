import { ShieldCheck, ShieldAlert } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import type { TimeSource } from "@/types";

/**
 * Shows whether a timestamp was verified by the external time service (External)
 * or stamped by the server fallback when that service was unavailable (Fallback).
 */
export function SourceBadge({ source }: { source: TimeSource | null }) {
  if (source === null) return <span className="text-muted-foreground">—</span>;

  if (source === "External") {
    return (
      <Badge variant="success" className="gap-1" title="Verified by the external time service">
        <ShieldCheck className="size-3" />
        Verified
      </Badge>
    );
  }

  return (
    <Badge
      variant="destructive"
      className="gap-1"
      title="Time service was unavailable — stamped from the server clock"
    >
      <ShieldAlert className="size-3" />
      Fallback
    </Badge>
  );
}
