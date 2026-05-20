'use client';

import { useLanguage } from '@/lib/i18n';

const BOOKING_COLORS: Record<string, string> = {
  Pending: 'bg-yellow-50 dark:bg-yellow-500/10 text-yellow-600 dark:text-yellow-400',
  Accepted: 'bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400',
  Rejected: 'bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400',
  Completed: 'bg-blue-50 dark:bg-blue-500/10 text-blue-600 dark:text-blue-400',
  Cancelled: 'bg-stone-100 dark:bg-stone-800 text-stone-500 dark:text-stone-400',
};

const BOOKING_KEYS: Record<string, string> = {
  Pending: 'statuses.pending',
  Accepted: 'statuses.accepted',
  Rejected: 'statuses.rejected',
  Completed: 'statuses.completed',
  Cancelled: 'statuses.cancelled',
};

const JOB_COLORS: Record<string, string> = {
  Open: 'bg-green-50 dark:bg-green-500/10 text-green-600 dark:text-green-400',
  InProgress: 'bg-blue-50 dark:bg-blue-500/10 text-blue-600 dark:text-blue-400',
  Completed: 'bg-stone-100 dark:bg-stone-800 text-stone-500 dark:text-stone-400',
  Cancelled: 'bg-red-50 dark:bg-red-500/10 text-red-600 dark:text-red-400',
};

const JOB_KEYS: Record<string, string> = {
  Open: 'statuses.open',
  InProgress: 'statuses.inProgress',
  Completed: 'statuses.completed',
  Cancelled: 'statuses.cancelled',
};

interface StatusBadgeProps {
  status: string;
  type: 'booking' | 'job';
}

export function StatusBadge({ status, type }: StatusBadgeProps) {
  const { t } = useLanguage();
  const colors = type === 'booking' ? BOOKING_COLORS : JOB_COLORS;
  const keys = type === 'booking' ? BOOKING_KEYS : JOB_KEYS;
  const fallback = 'bg-stone-100 dark:bg-stone-800 text-stone-900 dark:text-stone-100';

  return (
    <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${colors[status] || fallback}`}>
      {keys[status] ? t(keys[status]) : status}
    </span>
  );
}
