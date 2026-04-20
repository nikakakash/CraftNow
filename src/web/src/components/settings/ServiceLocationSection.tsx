'use client';

import { useState } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';

/**
 * Georgian cities we pre-list. Picking one sends "{city}, Georgia" to the
 * backend; Nominatim reliably resolves these to their city centers. Users can
 * also type a street-level address for better accuracy. Unknown cities aren't
 * supported in the dropdown — type the full address to use them.
 */
const CITIES = ['Tbilisi', 'Batumi', 'Kutaisi', 'Rustavi', 'Zugdidi', 'Gori'];

export function ServiceLocationSection() {
  const { t } = useLanguage();
  const [mode, setMode] = useState<'city' | 'custom'>('city');
  const [city, setCity] = useState<string>('Tbilisi');
  const [customAddress, setCustomAddress] = useState('');
  const [loading, setLoading] = useState(false);
  const [clearing, setClearing] = useState(false);
  const [status, setStatus] = useState<{ kind: 'ok' | 'err'; msg: string } | null>(null);

  const handleSave = async () => {
    const query = mode === 'city'
      ? `${city}, Georgia`
      : customAddress.trim();

    if (!query) return;

    setLoading(true);
    setStatus(null);
    try {
      await api.auth.updateProfile({ serviceLocationQuery: query });
      setStatus({ kind: 'ok', msg: t('settings.serviceLocationSaved') });
      setTimeout(() => setStatus(null), 3000);
    } catch (err) {
      setStatus({
        kind: 'err',
        msg: err instanceof Error ? err.message : t('common.errorOccurred'),
      });
    } finally {
      setLoading(false);
    }
  };

  const handleClear = async () => {
    setClearing(true);
    setStatus(null);
    try {
      await api.auth.updateProfile({ serviceLocationQuery: '' });
      setStatus({ kind: 'ok', msg: t('settings.serviceLocationCleared') });
      setTimeout(() => setStatus(null), 3000);
    } catch (err) {
      setStatus({
        kind: 'err',
        msg: err instanceof Error ? err.message : t('common.errorOccurred'),
      });
    } finally {
      setClearing(false);
    }
  };

  return (
    <GlassCard hover={false} className="p-6 mb-6">
      <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-2">
        {t('settings.serviceLocation')}
      </h2>
      <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">
        {t('settings.serviceLocationDesc')}
      </p>

      <div className="flex flex-col gap-4">
        {/* Mode toggle */}
        <div className="flex gap-2">
          <button
            type="button"
            onClick={() => setMode('city')}
            className={`px-3 py-1.5 rounded-lg text-sm transition-colors ${
              mode === 'city'
                ? 'bg-amber-50 text-amber-700 dark:bg-amber-500/10 dark:text-amber-400 border border-amber-500'
                : 'bg-white dark:bg-stone-800 text-stone-700 dark:text-stone-300 border border-stone-300 dark:border-stone-700'
            }`}
          >
            {t('settings.serviceLocationCity')}
          </button>
          <button
            type="button"
            onClick={() => setMode('custom')}
            className={`px-3 py-1.5 rounded-lg text-sm transition-colors ${
              mode === 'custom'
                ? 'bg-amber-50 text-amber-700 dark:bg-amber-500/10 dark:text-amber-400 border border-amber-500'
                : 'bg-white dark:bg-stone-800 text-stone-700 dark:text-stone-300 border border-stone-300 dark:border-stone-700'
            }`}
          >
            {t('settings.serviceLocationCustom')}
          </button>
        </div>

        {mode === 'city' ? (
          <select
            value={city}
            onChange={(e) => setCity(e.target.value)}
            className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-3 py-2 text-sm text-stone-900 dark:text-stone-100"
          >
            {CITIES.map((c) => (
              <option key={c} value={c}>{c}</option>
            ))}
          </select>
        ) : (
          <Input
            label={t('settings.serviceLocationAddress')}
            value={customAddress}
            onChange={(e) => setCustomAddress(e.target.value)}
            placeholder={t('settings.serviceLocationAddressPlaceholder')}
          />
        )}

        {status && (
          <div className={`p-3 rounded-lg text-sm ${
            status.kind === 'ok'
              ? 'bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400'
              : 'bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400'
          }`}>
            {status.msg}
          </div>
        )}

        <div className="flex gap-2">
          <Button
            variant="primary"
            onClick={handleSave}
            loading={loading}
            disabled={loading || (mode === 'custom' && !customAddress.trim())}
          >
            {t('settings.save')}
          </Button>
          <Button
            variant="secondary"
            onClick={handleClear}
            loading={clearing}
            disabled={clearing}
          >
            {t('settings.serviceLocationClear')}
          </Button>
        </div>
      </div>
    </GlassCard>
  );
}
