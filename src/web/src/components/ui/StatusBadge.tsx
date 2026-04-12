'use client';

import { cn } from "@/lib/utils";
import { useLanguage } from "@/lib/i18n";
import {
  STATUS_COLORS,
  JOB_STATUS_COLORS,
} from "@/lib/constants";
import type { BookingStatus, JobRequestStatus, BidStatus } from "@/lib/types";

interface StatusBadgeProps {
  status: number;
  type: "booking" | "job" | "bid";
}

const BOOKING_STATUS_KEYS: Record<number, string> = {
  1: 'statuses.pending',
  2: 'statuses.accepted',
  3: 'statuses.rejected',
  4: 'statuses.completed',
  5: 'statuses.cancelled',
};

const JOB_STATUS_KEYS: Record<number, string> = {
  1: 'statuses.open',
  2: 'statuses.inProgress',
  3: 'statuses.completed',
  4: 'statuses.cancelled',
};

const BID_STATUS_KEYS: Record<number, string> = {
  1: 'statuses.pending',
  2: 'statuses.accepted',
  3: 'statuses.rejected',
};

export function StatusBadge({ status, type }: StatusBadgeProps) {
  const { t } = useLanguage();
  let label: string;
  let colors: string;

  switch (type) {
    case "booking":
      label = BOOKING_STATUS_KEYS[status] ? t(BOOKING_STATUS_KEYS[status]) : String(status);
      colors = STATUS_COLORS[status] ?? "";
      break;
    case "job":
      label = JOB_STATUS_KEYS[status] ? t(JOB_STATUS_KEYS[status]) : String(status);
      colors = JOB_STATUS_COLORS[status as JobRequestStatus] ?? STATUS_COLORS[status] ?? "";
      break;
    case "bid":
      label = BID_STATUS_KEYS[status] ? t(BID_STATUS_KEYS[status]) : String(status);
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
