'use client';

import { useState, useEffect } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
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
  };
  /** Current portfolio URLs (owned by parent so PortfolioSection can co-edit). */
  portfolioUrls: string[];
}

export function ProfileSection({
  user, onPhotoUpdated, craftsmanHydration, portfolioUrls,
}: ProfileSectionProps) {
  const { t } = useLanguage();
  const isCraftsman = user.role === UserRole.Craftsman;

  const [firstName, setFirstName] = useState(() => user.fullName.split(' ')[0] ?? '');
  const [lastName, setLastName] = useState(() => user.fullName.split(' ').slice(1).join(' ') ?? '');
  const [phone, setPhone] = useState('');
  const [city, setCity] = useState('');
  const [bio, setBio] = useState('');
  const [trades, setTrades] = useState<TradeType[]>([]);
  const [availabilityNote, setAvailabilityNote] = useState('');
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
  }, [craftsmanHydration]);

  const toggleTrade = (trade: TradeType) =>
    setTrades(prev => prev.includes(trade) ? prev.filter(x => x !== trade) : [...prev, trade]);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError('');
    setSuccess('');
    try {
      await api.auth.updateProfile({
        firstName: firstName || undefined,
        lastName: lastName || undefined,
        phoneNumber: phone || undefined,
        city: city || undefined,
        bio: isCraftsman && bio ? bio : undefined,
        trades: isCraftsman && trades.length > 0 ? trades : undefined,
        availabilityNote: isCraftsman && availabilityNote ? availabilityNote : undefined,
        profilePhotoUrl: profilePhotoUrl || undefined,
        portfolioUrls: isCraftsman ? portfolioUrls : undefined,
      });
      setSuccess(t('settings.profileUpdated'));
      setTimeout(() => setSuccess(''), 3000);
    } catch (err) {
      setError(err instanceof Error ? err.message : t('common.errorOccurred'));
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
          </>
        )}

        {error && (
          <div className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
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
