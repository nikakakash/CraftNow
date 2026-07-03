'use client';

import { useState, useEffect } from 'react';
import { api } from '@/lib/api';
import { useLanguage, useErrorMessage } from '@/lib/i18n';
import { UserRole, TradeType } from '@/lib/types';
import { ALL_TRADES, TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import type { AuthUser } from '@/lib/auth-context';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Textarea } from '@/components/ui/Textarea';
import { Button } from '@/components/ui/Button';
import { ImageUpload } from '@/components/ui/ImageUpload';

interface ProfileSectionProps {
  user: AuthUser;
  /** Called when the profile photo changes so the auth context can re-broadcast it. */
  onPhotoUpdated: (url: string) => void;
  /** Called after a successful name change so the auth context reflects the new name immediately. */
  onUserUpdated?: (patch: Partial<AuthUser>) => void;
  /**
   * Optional hydration values from the craftsman profile (bio, city, phone, trades,
   * availabilityNote). Undefined for customer accounts or while loading.
   */
  craftsmanHydration?: {
    bio?: string;
    city?: string;
    phone?: string;
    trades?: TradeType[];
    availabilityNote?: string;
    portfolioUrls?: string[];
    hourlyRate?: number | null;
    /** Whether the craftsman is currently accepting new work. */
    isAvailable?: boolean;
  };
  /** Current portfolio URLs (owned by parent so PortfolioSection can co-edit). */
  portfolioUrls: string[];
}

export function ProfileSection({
  user, onPhotoUpdated, onUserUpdated, craftsmanHydration, portfolioUrls,
}: ProfileSectionProps) {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const isCraftsman = user.role === UserRole.Craftsman;

  const [firstName, setFirstName] = useState(() => user.fullName.split(' ')[0] ?? '');
  const [lastName, setLastName] = useState(() => user.fullName.split(' ').slice(1).join(' ') ?? '');
  const [phone, setPhone] = useState('');
  const [city, setCity] = useState('');
  const [bio, setBio] = useState('');
  const [trades, setTrades] = useState<TradeType[]>([]);
  const [availabilityNote, setAvailabilityNote] = useState('');
  // Null = not yet hydrated (treat as "don't send"). Actual bool after
  // hydration. Craftsman flips this to declare themselves busy vs. accepting.
  const [isAvailable, setIsAvailable] = useState<boolean | null>(null);
  // Kept as a string so the user can clear it cleanly; parsed on submit. Empty
  // string = don't send anything (leaves the existing value alone server-side).
  const [hourlyRate, setHourlyRate] = useState('');
  const [profilePhotoUrl, setProfilePhotoUrl] = useState(user.profilePhotoUrl ?? '');
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState('');
  const [error, setError] = useState('');

  useEffect(() => {
    if (!craftsmanHydration) return;
    if (craftsmanHydration.bio) setBio(craftsmanHydration.bio);
    if (craftsmanHydration.city) setCity(craftsmanHydration.city);
    if (craftsmanHydration.phone) setPhone(craftsmanHydration.phone);
    if (craftsmanHydration.trades) setTrades(craftsmanHydration.trades);
    if (craftsmanHydration.availabilityNote) setAvailabilityNote(craftsmanHydration.availabilityNote);
    if (craftsmanHydration.hourlyRate != null) setHourlyRate(String(craftsmanHydration.hourlyRate));
    if (typeof craftsmanHydration.isAvailable === 'boolean') {
      setIsAvailable(craftsmanHydration.isAvailable);
    }
  }, [craftsmanHydration]);

  const toggleTrade = (trade: TradeType) =>
    setTrades(prev => prev.includes(trade) ? prev.filter(x => x !== trade) : [...prev, trade]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError('');
    setSuccess('');
    try {
      // Parse rate: empty string → don't send (leave alone). Anything else
      // should be a non-negative number within the server's [0, 10000] range.
      let rateToSend: number | undefined;
      if (isCraftsman && hourlyRate.trim() !== '') {
        const parsed = Number(hourlyRate);
        if (Number.isFinite(parsed) && parsed >= 0 && parsed <= 10000) {
          rateToSend = parsed;
        } else {
          throw new Error(t('settings.hourlyRateInvalid') || 'Hourly rate must be between 0 and 10000');
        }
      }

      await api.auth.updateProfile({
        firstName: firstName || undefined,
        lastName: lastName || undefined,
        phoneNumber: phone || undefined,
        city: city || undefined,
        bio: isCraftsman && bio ? bio : undefined,
        trades: isCraftsman && trades.length > 0 ? trades : undefined,
        availabilityNote: isCraftsman && availabilityNote ? availabilityNote : undefined,
        hourlyRate: rateToSend,
        // Only send when we've hydrated a value — avoids clobbering the
        // server-side default on the first save for fresh accounts.
        isAvailable: isCraftsman && isAvailable !== null ? isAvailable : undefined,
        profilePhotoUrl: profilePhotoUrl || undefined,
        portfolioUrls: isCraftsman ? portfolioUrls : undefined,
      });
      // Patch the in-memory auth user so the navbar, dashboard greeting,
      // etc. reflect the new name immediately without a page reload.
      if (onUserUpdated && (firstName || lastName)) {
        const parts = [firstName || user.fullName.split(' ')[0], lastName || user.fullName.split(' ').slice(1).join(' ')];
        onUserUpdated({ fullName: parts.join(' ').trim() });
      }
      setSuccess(t('settings.profileUpdated'));
      setTimeout(() => setSuccess(''), 3000);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <GlassCard hover={false} className="p-6 mb-6">
      <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-6">
        {t('settings.profile')}
      </h2>
      <form onSubmit={handleSave} className="flex flex-col gap-5">
        <div className="flex flex-col items-center gap-2">
          <ImageUpload
            onUpload={(url) => { setProfilePhotoUrl(url); onPhotoUpdated(url); }}
            type="profiles"
            currentImage={profilePhotoUrl || undefined}
          />
          <span className="text-stone-400 dark:text-stone-500 text-xs">{t('settings.profilePhoto')}</span>
        </div>

        <div className="grid grid-cols-2 gap-4">
          <Input label={t('settings.firstName')} value={firstName} onChange={(e) => setFirstName(e.target.value)} />
          <Input label={t('settings.lastName')} value={lastName} onChange={(e) => setLastName(e.target.value)} />
        </div>

        <Input
          label={t('settings.phone')} value={phone}
          onChange={(e) => setPhone(e.target.value)} placeholder="+995 5XX XXX XXX"
        />
        <Input
          label={t('settings.city')} value={city}
          onChange={(e) => setCity(e.target.value)} placeholder={t('settings.cityPlaceholder')}
        />

        {isCraftsman && (
          <>
            <Textarea
              label={t('settings.bio')} value={bio}
              onChange={(e) => setBio(e.target.value)} placeholder={t('settings.bioPlaceholder')}
            />
            <div>
              <label className="block text-sm text-stone-500 dark:text-stone-400 mb-2">
                {t('settings.specialty')}
              </label>
              <div className="flex flex-wrap gap-2">
                {ALL_TRADES.map((trade) => {
                  const isSelected = trades.includes(trade);
                  return (
                    <button
                      key={trade}
                      type="button"
                      onClick={() => toggleTrade(trade)}
                      className={`px-4 py-2 rounded-xl border text-sm transition-all duration-300 flex items-center gap-2 ${
                        isSelected
                          ? 'border-amber-500 bg-amber-50 dark:bg-amber-500/10 text-amber-600 dark:text-amber-400'
                          : 'border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-stone-500 dark:text-stone-400 hover:border-amber-500/30'
                      }`}
                    >
                      <span>{TRADE_ICONS[trade]}</span>
                      <span>{t(`trades.${TRADE_KEYS[trade]}`)}</span>
                    </button>
                  );
                })}
              </div>
            </div>
            <Input
              label={t('settings.availability')} value={availabilityNote}
              onChange={(e) => setAvailabilityNote(e.target.value)} placeholder={t('settings.availabilityPlaceholder')}
            />

            {/* "Accepting new work" toggle. Controls the green dot + availableOnly
                filter in search. Nothing else on the server flips this — accepting
                a booking or bid does not change it. The craftsman owns the state. */}
            <div
              className="flex items-center justify-between gap-4 p-4 rounded-[10px] border-[1.5px]"
              style={{ borderColor: 'var(--line-soft)' }}
            >
              <div className="min-w-0">
                <div
                  className="font-mono uppercase tracking-[0.08em] mb-1"
                  style={{ fontSize: 11, opacity: 0.65 }}
                >
                  {t('settings.acceptingWorkLabel') || 'Accepting new work'}
                </div>
                <div className="text-[12px] opacity-60 leading-relaxed">
                  {t('settings.acceptingWorkHelp') ||
                    'Turn off to hide the green "available" dot. You\'ll still be searchable.'}
                </div>
              </div>
              <button
                type="button"
                role="switch"
                aria-checked={isAvailable === true}
                aria-label={t('settings.acceptingWorkLabel') || 'Accepting new work'}
                onClick={() => setIsAvailable((v) => (v === false ? true : false))}
                className="relative flex-shrink-0 rounded-full transition-colors cursor-pointer border-0"
                style={{
                  width: 44,
                  height: 24,
                  background: isAvailable === false ? 'var(--line-soft)' : '#2FB673',
                }}
              >
                <span
                  className="absolute top-0.5 rounded-full transition-all"
                  style={{
                    width: 20,
                    height: 20,
                    background: '#fff',
                    left: isAvailable === false ? 2 : 22,
                    boxShadow: '0 1px 3px rgba(0,0,0,0.2)',
                  }}
                />
              </button>
            </div>

            <Input
              label={t('settings.hourlyRate') || 'Hourly rate (\u20BE)'}
              type="number"
              min={0}
              max={10000}
              step={1}
              value={hourlyRate}
              onChange={(e) => setHourlyRate(e.target.value)}
              placeholder={t('settings.hourlyRatePlaceholder') || 'e.g. 55'}
            />
          </>
        )}

        {error && (
          <div role="alert" className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
            {error}
          </div>
        )}
        {success && (
          <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm">
            {success}
          </div>
        )}

        <Button type="submit" variant="primary" className="w-full" loading={loading} disabled={loading}>
          {t('settings.save')}
        </Button>
      </form>
    </GlassCard>
  );
}
