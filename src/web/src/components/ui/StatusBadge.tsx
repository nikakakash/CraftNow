'use client';

import { cn } from "@/lib/utils";
import { useLanguage } from "@/lib/i18n";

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
  1: 'statuses.applied',
  2: 'statuses.accepted',
  3: 'statuses.rejected',
  4: 'statuses.offered',
  5: 'statuses.declined',
};

/**
 * Mono-type hairline status chip. The editorial redesign dropped color-coded
 * backgrounds — accepted and rejected read the same visually, both as neutral
 * facts. If semantic color is later needed, add an `accent`/`muted` prop
 * rather than bringing back the amber/red/green palette wholesale.
 */
export function StatusBadge({ status, type }: StatusBadgeProps) {
  const { t } = useLanguage();
  let label: string;

  switch (type) {
    case "booking":
      label = BOOKING_STATUS_KEYS[status] ? t(BOOKING_STATUS_KEYS[status]) : String(status);
      break;
    case "job":
      label = JOB_STATUS_KEYS[status] ? t(JOB_STATUS_KEYS[status]) : String(status);
      break;
    case "bid":
      label = BID_STATUS_KEYS[status] ? t(BID_STATUS_KEYS[status]) : String(status);
      break;
  }

  return (
    <span
      className={cn(
        "inline-flex items-center font-mono uppercase",
        "px-2.5 py-0.5 rounded-full text-[10px] tracking-[0.06em]",
        "border border-[var(--line-soft)]",
      )}
      style={{ color: "var(--ink)", opacity: 0.75 }}
    >
      {label}
    </span>
  );
}
