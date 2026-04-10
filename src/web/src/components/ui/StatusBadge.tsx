import { cn } from "@/lib/utils";
import {
  BOOKING_STATUS_LABELS,
  JOB_STATUS_LABELS,
  BID_STATUS_LABELS,
  STATUS_COLORS,
  JOB_STATUS_COLORS,
} from "@/lib/constants";
import type { BookingStatus, JobRequestStatus, BidStatus } from "@/lib/types";

interface StatusBadgeProps {
  status: number;
  type: "booking" | "job" | "bid";
}

export function StatusBadge({ status, type }: StatusBadgeProps) {
  let label: string;
  let colors: string;

  switch (type) {
    case "booking":
      label = BOOKING_STATUS_LABELS[status as BookingStatus] ?? String(status);
      colors = STATUS_COLORS[status] ?? "";
      break;
    case "job":
      label = JOB_STATUS_LABELS[status as JobRequestStatus] ?? String(status);
      colors = JOB_STATUS_COLORS[status as JobRequestStatus] ?? STATUS_COLORS[status] ?? "";
      break;
    case "bid":
      label = BID_STATUS_LABELS[status as BidStatus] ?? String(status);
      colors = STATUS_COLORS[status] ?? "";
      break;
  }

  return (
    <span
      className={cn(
        "inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium",
        colors
      )}
    >
      {label}
    </span>
  );
}
