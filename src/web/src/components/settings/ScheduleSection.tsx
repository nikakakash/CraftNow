'use client';

import { useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import type { AvailableSlot } from '@/lib/types';
import { GlassCard } from '@/components/ui/GlassCard';
import { Button } from '@/components/ui/Button';

type SlotRow = AvailableSlot & { enabled: boolean };

const DEFAULT_ROWS: SlotRow[] = [1, 2, 3, 4, 5, 6, 0].map((d) => ({
  dayOfWeek: d, startTime: '09:00', endTime: '18:00', enabled: false,
}));

const TIME_OPTIONS: string[] = (() => {
  const out: string[] = [];
  for (let h = 6; h <= 23; h++) {
    out.push(`${String(h).padStart(2, '0')}:00`);
    out.push(`${String(h).padStart(2, '0')}:30`);
  }
  return out;
})();

interface ScheduleSectionProps {
  /** JSON-encoded <c>AvailableSlot[]</c> from the craftsman profile, or undefined. */
  scheduleJson?: string;
}

export function ScheduleSection({ scheduleJson }: ScheduleSectionProps) {
  const { t } = useLanguage();

  const [rows, setRows] = useState<SlotRow[]>(() => {
    if (!scheduleJson) return DEFAULT_ROWS;
    try {
      const parsed: AvailableSlot[] = JSON.parse(scheduleJson);
      if (!parsed.length) return DEFAULT_ROWS;
      return DEFAULT_ROWS.map((row) => {
        const match = parsed.find((p) => p.dayOfWeek === row.dayOfWeek);
        return match ? { ...match, enabled: true } : row;
      });
    } catch { return DEFAULT_ROWS; }
  });

  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState('');

  const dayNames = [t('days.sun'), t('days.mon'), t('days.tue'), t('days.wed'), t('days.thu'), t('days.fri'), t('days.sat')];

  const patchRow = (idx: number, patch: Partial<SlotRow>) =>
    setRows(prev => prev.map((row, i) => i === idx ? { ...row, ...patch } : row));

  const handleSave = async () => {
    setLoading(true);
    const enabled = rows
      .filter((s) => s.enabled)
      .map(({ dayOfWeek, startTime, endTime }) => ({ dayOfWeek, startTime, endTime }));
    try {
      await api.auth.updateProfile({ availabilitySchedule: JSON.stringify(enabled) });
      setSuccess(t('settings.profileUpdated'));
      setTimeout(() => setSuccess(''), 3000);
    } catch { /* surfaced elsewhere */ }
    setLoading(false);
  };

  return (
    <GlassCard hover={false} className="p-6 mb-6">
      <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-2">
        {t('settings.schedule')}
      </h2>
      <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">{t('settings.scheduleDesc')}</p>

      <div className="flex flex-col gap-3">
        {rows.map((slot, idx) => (
          <div key={slot.dayOfWeek} className="flex items-center gap-3 py-2 px-3 rounded-lg bg-stone-50 dark:bg-stone-800/50">
            <span className="text-sm font-medium text-stone-900 dark:text-stone-100 w-24 shrink-0">
              {dayNames[slot.dayOfWeek]}
            </span>
            <button
              type="button"
              onClick={() => patchRow(idx, { enabled: !slot.enabled })}
              className={`w-12 h-6 rounded-full transition-all duration-300 relative shrink-0 ${
                slot.enabled
                  ? 'bg-emerald-500'
                  : 'bg-stone-300 dark:bg-stone-600 border border-stone-300 dark:border-stone-600'
              }`}
            >
              <span className={`absolute top-1 w-4 h-4 rounded-full bg-white shadow-sm transition-all duration-300 ${slot.enabled ? 'left-7' : 'left-1'}`} />
            </button>
            {slot.enabled && (
              <>
                <select
                  value={slot.startTime}
                  onChange={(e) => patchRow(idx, { startTime: e.target.value })}
                  className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-2 py-1 text-sm text-stone-900 dark:text-stone-100"
                >
                  {TIME_OPTIONS.map((tm) => <option key={tm} value={tm}>{tm}</option>)}
                </select>
                <span className="text-stone-500 dark:text-stone-400 text-sm">-</span>
                <select
                  value={slot.endTime}
                  onChange={(e) => patchRow(idx, { endTime: e.target.value })}
                  className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-2 py-1 text-sm text-stone-900 dark:text-stone-100"
                >
                  {TIME_OPTIONS.map((tm) => <option key={tm} value={tm}>{tm}</option>)}
                </select>
              </>
            )}
          </div>
        ))}
      </div>

      {success && (
        <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm mt-4">
          {success}
        </div>
      )}

      <Button
        variant="primary" className="w-full mt-4"
        loading={loading} disabled={loading}
        onClick={handleSave}
      >
        {t('settings.save')}
      </Button>
    </GlassCard>
  );
}
