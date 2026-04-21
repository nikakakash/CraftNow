'use client';

import { useEffect, useState } from 'react';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import {
  setCachedPresenceMode,
} from '@/lib/craftsman-presence-cache';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';

/**
 * Georgian cities we pre-list. Picking one sends "{city}, Georgia" to the
 * backend; Nominatim reliably resolves these to city centers. Craftsmen can
 * also type a street-level address for better accuracy.
 */
const CITIES = ['Tbilisi', 'Batumi', 'Kutaisi', 'Rustavi', 'Zugdidi', 'Gori'];

type PresenceMode = 'Off' | 'Static' | 'Live';

/**
 * Settings panel for a craftsman's map visibility + home-base location.
 *
 * Two concerns handled together because they're tightly coupled:
 * 1. <b>Map presence mode</b> (Off / Static / Live) — whether and how the
 *    craftsman appears on <c>/craftsmen?view=map</c>.
 * 2. <b>Workshop / home base</b> — the geocoded lat/lng used by Static mode
 *    AND by the job-distance badges on <c>/jobs</c> (Option C feature).
 *
 * On mount we fetch the current profile so the radio reflects the server state.
 * Saving the mode and saving the location are separate actions — the craftsman
 * can refine their address without touching the mode, and vice versa.
 */
export function ServiceLocationSection() {
  const { user } = useAuth();
  const { t } = useLanguage();

  const [presenceMode, setPresenceMode] = useState<PresenceMode>('Off');
  const [hasServiceCoord, setHasServiceCoord] = useState(false);
  const [modeSaving, setModeSaving] = useState(false);

  const [locMode, setLocMode] = useState<'city' | 'custom'>('city');
  const [city, setCity] = useState<string>('Tbilisi');
  const [customAddress, setCustomAddress] = useState('');
  const [locSaving, setLocSaving] = useState(false);
  const [clearing, setClearing] = useState(false);

  const [status, setStatus] = useState<{ kind: 'ok' | 'err'; msg: string } | null>(null);

  // Hydrate from the profile on mount. We only need the two fields we display
  // (mapPresenceMode + whether a coord is set). The profile endpoint currently
  // doesn't expose the coord itself (we deliberately kept it private), so we
  // infer its presence from the availabilitySchedule-like hints that come back.
  useEffect(() => {
    if (!user) return;
    let cancelled = false;
    api.craftsmen.get(user.userId)
      .then((profile) => {
        if (cancelled) return;
        const mode = profile.mapPresenceMode ?? 'Off';
        setPresenceMode(mode);
        // Prime the navbar cache — saves a fetch the next time the toggle
        // mounts. Opportunistic since we already have the profile in hand.
        setCachedPresenceMode(user.userId, mode);
        // There's no `hasServiceCoord` field; assume true if the craftsman has
        // any non-default city set OR if they're already in Static mode (which
        // the backend wouldn't have let them enter without a coord).
        setHasServiceCoord(mode === 'Static' || !!profile.city);
      })
      .catch(() => { /* fall back to defaults */ });
    return () => { cancelled = true; };
  }, [user]);

  const flashStatus = (kind: 'ok' | 'err', msg: string) => {
    setStatus({ kind, msg });
    setTimeout(() => setStatus(null), 3000);
  };

  const handleModeChange = async (next: PresenceMode) => {
    if (next === presenceMode) return;
    setModeSaving(true);
    try {
      await api.auth.updateProfile({ mapPresenceMode: next });
      setPresenceMode(next);
      // Write-through to the navbar cache so PresenceToggle reflects the new
      // state on next render without waiting for TTL or hitting the profile
      // endpoint again.
      if (user) setCachedPresenceMode(user.userId, next);
      flashStatus('ok', t('settings.mapPresence.saved'));
    } catch (err) {
      flashStatus('err', err instanceof Error ? err.message : t('common.errorOccurred'));
    } finally {
      setModeSaving(false);
    }
  };

  const handleLocationSave = async () => {
    const query = locMode === 'city' ? `${city}, Georgia` : customAddress.trim();
    if (!query) return;

    setLocSaving(true);
    try {
      await api.auth.updateProfile({ serviceLocationQuery: query });
      setHasServiceCoord(true);
      flashStatus('ok', t('settings.serviceLocationSaved'));
    } catch (err) {
      flashStatus('err', err instanceof Error ? err.message : t('common.errorOccurred'));
    } finally {
      setLocSaving(false);
    }
  };

  const handleLocationClear = async () => {
    setClearing(true);
    try {
      await api.auth.updateProfile({ serviceLocationQuery: '' });
      setHasServiceCoord(false);
      // If the craftsman cleared their location while in Static mode, the
      // server leaves the mode alone — but Static without a coord won't show
      // on the map. Nudge them to switch to Off or re-set a location.
      flashStatus('ok', t('settings.serviceLocationCleared'));
    } catch (err) {
      flashStatus('err', err instanceof Error ? err.message : t('common.errorOccurred'));
    } finally {
      setClearing(false);
    }
  };

  const modeOptions: { value: PresenceMode; label: string; desc: string }[] = [
    { value: 'Off', label: t('settings.mapPresence.off'), desc: t('settings.mapPresence.offDesc') },
    { value: 'Static', label: t('settings.mapPresence.static'), desc: t('settings.mapPresence.staticDesc') },
    { value: 'Live', label: t('settings.mapPresence.live'), desc: t('settings.mapPresence.liveDesc') },
  ];

  return (
    <GlassCard hover={false} className="p-6 mb-6">
      <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-2">
        {t('settings.mapPresence.title')}
      </h2>
      <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">
        {t('settings.mapPresence.privacyNote')}
      </p>

      {/* 3-way mode radio */}
      <div className="flex flex-col gap-2 mb-6">
        {modeOptions.map((opt) => {
          const isActive = presenceMode === opt.value;
          const disabled = modeSaving
            || (opt.value === 'Static' && !hasServiceCoord && presenceMode !== 'Static');

          return (
            <label
              key={opt.value}
              className={`flex items-start gap-3 p-3 rounded-lg border cursor-pointer transition-colors ${
                isActive
                  ? 'border-amber-500 bg-amber-50 dark:bg-amber-500/10'
                  : 'border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 hover:border-stone-400'
              } ${disabled ? 'opacity-60 cursor-not-allowed' : ''}`}
            >
              <input
                type="radio"
                name="mapPresenceMode"
                value={opt.value}
                checked={isActive}
                disabled={disabled}
                onChange={() => handleModeChange(opt.value)}
                className="mt-1 w-4 h-4 text-amber-500 focus:ring-amber-500/50"
              />
              <div className="flex-1 min-w-0">
                <div className="text-sm font-medium text-stone-900 dark:text-stone-100">
                  {opt.label}
                </div>
                <div className="text-xs text-stone-500 dark:text-stone-400 mt-0.5">
                  {opt.desc}
                </div>
                {opt.value === 'Static' && !hasServiceCoord && (
                  <div className="text-xs text-amber-600 dark:text-amber-400 mt-1">
                    {t('settings.mapPresence.needLocationFirst')}
                  </div>
                )}
              </div>
            </label>
          );
        })}
      </div>

      {/* Service location input — dual purpose (static pin + job distance) */}
      <h3 className="text-base font-semibold text-stone-900 dark:text-stone-100 mb-1">
        {t('settings.serviceLocation')}
      </h3>
      <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">
        {t('settings.serviceLocationDesc')}
      </p>

      <div className="flex flex-col gap-4">
        <div className="flex gap-2">
          <button
            type="button"
            onClick={() => setLocMode('city')}
            className={`px-3 py-1.5 rounded-lg text-sm transition-colors ${
              locMode === 'city'
                ? 'bg-amber-50 text-amber-700 dark:bg-amber-500/10 dark:text-amber-400 border border-amber-500'
                : 'bg-white dark:bg-stone-800 text-stone-700 dark:text-stone-300 border border-stone-300 dark:border-stone-700'
            }`}
          >
            {t('settings.serviceLocationCity')}
          </button>
          <button
            type="button"
            onClick={() => setLocMode('custom')}
            className={`px-3 py-1.5 rounded-lg text-sm transition-colors ${
              locMode === 'custom'
                ? 'bg-amber-50 text-amber-700 dark:bg-amber-500/10 dark:text-amber-400 border border-amber-500'
                : 'bg-white dark:bg-stone-800 text-stone-700 dark:text-stone-300 border border-stone-300 dark:border-stone-700'
            }`}
          >
            {t('settings.serviceLocationCustom')}
          </button>
        </div>

        {locMode === 'city' ? (
          <select
            value={city}
            onChange={(e) => setCity(e.target.value)}
            className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-3 py-2 text-sm text-stone-900 dark:text-stone-100"
          >
            {CITIES.map((c) => <option key={c} value={c}>{c}</option>)}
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
            onClick={handleLocationSave}
            loading={locSaving}
            disabled={locSaving || (locMode === 'custom' && !customAddress.trim())}
          >
            {t('settings.save')}
          </Button>
          <Button
            variant="secondary"
            onClick={handleLocationClear}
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
