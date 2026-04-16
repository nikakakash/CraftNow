'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { UserRole, TradeType, AvailableSlot } from '@/lib/types';
import { imageUrl } from '@/lib/utils';
import { ALL_TRADES, TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import { GlassCard } from '@/components/ui/GlassCard';
import { Input } from '@/components/ui/Input';
import { Textarea } from '@/components/ui/Textarea';
import { Button } from '@/components/ui/Button';
import { Spinner } from '@/components/ui/Spinner';
import { ImageUpload } from '@/components/ui/ImageUpload';

export default function SettingsPage() {
  const router = useRouter();
  const { user, isLoading: authLoading, updateProfilePhoto } = useAuth();
  const { t } = useLanguage();

  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [phone, setPhone] = useState('');
  const [city, setCity] = useState('');
  const [bio, setBio] = useState('');
  const [trades, setTrades] = useState<TradeType[]>([]);
  const [availabilityNote, setAvailabilityNote] = useState('');
  const [profilePhotoUrl, setProfilePhotoUrl] = useState('');
  const [profileLoading, setProfileLoading] = useState(false);
  const [profileSuccess, setProfileSuccess] = useState('');
  const [profileError, setProfileError] = useState('');

  // Portfolio & Verification & Schedule state
  const [portfolioUrls, setPortfolioUrls] = useState<string[]>([]);
  const [verificationStatus, setVerificationStatus] = useState<string>('None');
  const [verificationDeniedReason, setVerificationDeniedReason] = useState('');
  const [verificationDocumentUrl, setVerificationDocumentUrl] = useState('');
  const [verificationLoading, setVerificationLoading] = useState(false);
  const [verificationSuccess, setVerificationSuccess] = useState('');
  const [scheduleSlots, setScheduleSlots] = useState<(AvailableSlot & { enabled: boolean })[]>(
    [1, 2, 3, 4, 5, 6, 0].map((d) => ({ dayOfWeek: d, startTime: '09:00', endTime: '18:00', enabled: false }))
  );
  const [scheduleLoading, setScheduleLoading] = useState(false);
  const [scheduleSuccess, setScheduleSuccess] = useState('');

  const [currentPassword, setCurrentPassword] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [passwordLoading, setPasswordLoading] = useState(false);
  const [passwordSuccess, setPasswordSuccess] = useState('');
  const [passwordError, setPasswordError] = useState('');

  useEffect(() => {
    if (!authLoading && !user) {
      router.push('/auth/login?redirect=/settings');
    }
  }, [user, authLoading, router]);

  useEffect(() => {
    if (user) {
      const parts = user.fullName.split(' ');
      setFirstName(parts[0] || '');
      setLastName(parts.slice(1).join(' ') || '');

      // Fetch craftsman profile to populate portfolio, verification, schedule
      if (user.role === UserRole.Craftsman) {
        api.craftsmen.get(user.userId).then((profile) => {
          if (profile.portfolioUrls) setPortfolioUrls(profile.portfolioUrls);
          if (profile.bio) setBio(profile.bio);
          if (profile.city) setCity(profile.city);
          if (profile.phoneNumber) setPhone(profile.phoneNumber);
          if (profile.trades) setTrades(profile.trades);
          if (profile.availabilityNote) setAvailabilityNote(profile.availabilityNote);
          if (profile.availabilitySchedule) {
            try {
              const slots: AvailableSlot[] = JSON.parse(profile.availabilitySchedule);
              if (slots.length > 0) {
                setScheduleSlots((prev) =>
                  prev.map((s) => {
                    const match = slots.find((sl) => sl.dayOfWeek === s.dayOfWeek);
                    return match ? { ...match, enabled: true } : s;
                  })
                );
              }
            } catch { /* ignore */ }
          }
        }).catch(() => {});

        // Fetch admin user data for verification status
        api.admin.getUser(user.userId).then((adminUser) => {
          if (adminUser.verificationStatus) setVerificationStatus(adminUser.verificationStatus);
          if (adminUser.verificationDeniedReason) setVerificationDeniedReason(adminUser.verificationDeniedReason);
        }).catch(() => {});
      }
    }
  }, [user]);

  if (authLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  if (!user) return null;

  const isCraftsman = user.role === UserRole.Craftsman;

  const handleProfileSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setProfileLoading(true);
    setProfileError('');
    setProfileSuccess('');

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
      setProfileSuccess(t('settings.profileUpdated'));
      setTimeout(() => setProfileSuccess(''), 3000);
    } catch (err) {
      setProfileError(
        err instanceof Error ? err.message : t('common.errorOccurred')
      );
    } finally {
      setProfileLoading(false);
    }
  };

  const handlePasswordChange = async (e: React.FormEvent) => {
    e.preventDefault();
    setPasswordError('');
    setPasswordSuccess('');

    if (newPassword !== confirmPassword) {
      setPasswordError(t('settings.passwordMismatch'));
      return;
    }

    if (newPassword.length < 6) {
      setPasswordError(t('settings.passwordTooShort'));
      return;
    }

    setPasswordLoading(true);

    try {
      await api.auth.changePassword({
        currentPassword,
        newPassword,
      });
      setPasswordSuccess(t('settings.passwordChanged'));
      setCurrentPassword('');
      setNewPassword('');
      setConfirmPassword('');
      setTimeout(() => setPasswordSuccess(''), 3000);
    } catch (err) {
      setPasswordError(
        err instanceof Error ? err.message : t('common.errorOccurred')
      );
    } finally {
      setPasswordLoading(false);
    }
  };

  const handleTradeToggle = (trade: TradeType) => {
    setTrades((prev) =>
      prev.includes(trade)
        ? prev.filter((t) => t !== trade)
        : [...prev, trade]
    );
  };

  return (
    <div className="min-h-screen py-8 px-4 max-w-2xl mx-auto">
      <h1 className="text-3xl font-bold mb-2 text-stone-900 dark:text-stone-100 font-extrabold animate-fade-in">
        {t('settings.title')}
      </h1>
      <p className="text-stone-500 dark:text-stone-400 mb-8 animate-fade-in">
        {t('settings.subtitle')}
      </p>

      {/* Section 1: Profile */}
      <GlassCard hover={false} className="p-6 mb-6">
        <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-6">
          {t('settings.profile')}
        </h2>

        <form onSubmit={handleProfileSave} className="flex flex-col gap-5">
          <div className="flex flex-col items-center gap-2">
            <ImageUpload
              onUpload={(url) => { setProfilePhotoUrl(url); updateProfilePhoto(url); }}
              type="profiles"
              currentImage={profilePhotoUrl || undefined}
            />
            <span className="text-stone-400 dark:text-stone-500 text-xs">{t('settings.profilePhoto')}</span>
          </div>

          <div className="grid grid-cols-2 gap-4">
            <Input
              label={t('settings.firstName')}
              value={firstName}
              onChange={(e) => setFirstName(e.target.value)}
            />
            <Input
              label={t('settings.lastName')}
              value={lastName}
              onChange={(e) => setLastName(e.target.value)}
            />
          </div>

          <Input
            label={t('settings.phone')}
            value={phone}
            onChange={(e) => setPhone(e.target.value)}
            placeholder="+995 5XX XXX XXX"
          />

          <Input
            label={t('settings.city')}
            value={city}
            onChange={(e) => setCity(e.target.value)}
            placeholder={t('settings.cityPlaceholder')}
          />

          {isCraftsman && (
            <>
              <Textarea
                label={t('settings.bio')}
                value={bio}
                onChange={(e) => setBio(e.target.value)}
                placeholder={t('settings.bioPlaceholder')}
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
                        onClick={() => handleTradeToggle(trade)}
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
                label={t('settings.availability')}
                value={availabilityNote}
                onChange={(e) => setAvailabilityNote(e.target.value)}
                placeholder={t('settings.availabilityPlaceholder')}
              />
            </>
          )}

          {profileError && (
            <div className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
              {profileError}
            </div>
          )}

          {profileSuccess && (
            <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm">
              {profileSuccess}
            </div>
          )}

          <Button
            type="submit"
            variant="primary"
            className="w-full"
            loading={profileLoading}
            disabled={profileLoading}
          >
            {t('settings.save')}
          </Button>
        </form>
      </GlassCard>

      {/* Section: Portfolio (craftsmen only) */}
      {isCraftsman && (
        <GlassCard hover={false} className="p-6 mb-6">
          <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-2">
            {t('settings.portfolio')}
          </h2>
          <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">{t('settings.portfolioDesc')}</p>

          {/* Existing portfolio thumbnails */}
          {portfolioUrls.length > 0 && (
            <div className="grid grid-cols-3 sm:grid-cols-5 gap-3 mb-4">
              {portfolioUrls.map((url, i) => (
                <div key={i} className="relative aspect-square rounded-xl overflow-hidden border border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800">
                  {/* eslint-disable-next-line @next/next/no-img-element */}
                  <img src={imageUrl(url)} alt="" className="w-full h-full object-cover" />
                  <button
                    type="button"
                    onClick={() => setPortfolioUrls((prev) => prev.filter((_, idx) => idx !== i))}
                    className="absolute top-1 right-1 w-6 h-6 rounded-full bg-black/70 text-white flex items-center justify-center text-xs hover:bg-red-500 transition-colors"
                  >
                    x
                  </button>
                </div>
              ))}
            </div>
          )}

          <ImageUpload
            multiple
            onUpload={() => {}}
            onMultiUpload={(urls) => setPortfolioUrls((prev) => [...prev, ...urls.filter((u) => !prev.includes(u))])}
            type="portfolio"
            maxFiles={10}
          />
        </GlassCard>
      )}

      {/* Section: Verification (craftsmen only) */}
      {isCraftsman && (
        <GlassCard hover={false} className="p-6 mb-6">
          <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-2">
            {t('settings.verification')}
          </h2>
          <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">{t('settings.verificationDesc')}</p>

          {/* Status badge */}
          {verificationStatus === 'None' && (
            <div className="p-3 rounded-lg bg-stone-50 dark:bg-stone-800/50 border border-stone-200 dark:border-stone-700 text-stone-500 dark:text-stone-400 text-sm mb-4">
              {t('settings.verificationNone')}
            </div>
          )}
          {verificationStatus === 'Pending' && (
            <div className="p-3 rounded-lg bg-yellow-50 dark:bg-yellow-500/10 border border-yellow-200 dark:border-yellow-500/30 text-yellow-600 dark:text-yellow-400 text-sm mb-4">
              {t('settings.verificationPending')}
            </div>
          )}
          {verificationStatus === 'Approved' && (
            <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm mb-4">
              {t('settings.verificationApproved')}
            </div>
          )}
          {verificationStatus === 'Denied' && (
            <div className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm mb-4">
              {t('settings.verificationDenied')}{verificationDeniedReason ? `: ${verificationDeniedReason}` : ''}
            </div>
          )}

          {/* Upload document if None or Denied */}
          {(verificationStatus === 'None' || verificationStatus === 'Denied') && (
            <div className="flex flex-col gap-4">
              <ImageUpload
                onUpload={(url) => setVerificationDocumentUrl(url)}
                type="verifications"
                currentImage={verificationDocumentUrl || undefined}
              />
              {verificationSuccess && (
                <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm">
                  {verificationSuccess}
                </div>
              )}
              <Button
                variant="primary"
                disabled={!verificationDocumentUrl || verificationLoading}
                loading={verificationLoading}
                onClick={async () => {
                  setVerificationLoading(true);
                  try {
                    await api.auth.updateProfile({ verificationDocumentUrl });
                    setVerificationStatus('Pending');
                    setVerificationSuccess(t('settings.verificationPending'));
                    setTimeout(() => setVerificationSuccess(''), 3000);
                  } catch { /* ignore */ }
                  setVerificationLoading(false);
                }}
              >
                {t('settings.uploadDocument')}
              </Button>
            </div>
          )}
        </GlassCard>
      )}

      {/* Section: Schedule Editor (craftsmen only) */}
      {isCraftsman && (
        <GlassCard hover={false} className="p-6 mb-6">
          <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-2">
            {t('settings.schedule')}
          </h2>
          <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">{t('settings.scheduleDesc')}</p>

          <div className="flex flex-col gap-3">
            {scheduleSlots.map((slot, idx) => {
              const dayNames = [t('days.sun'), t('days.mon'), t('days.tue'), t('days.wed'), t('days.thu'), t('days.fri'), t('days.sat')];
              const timeOptions: string[] = [];
              for (let h = 6; h <= 23; h++) {
                timeOptions.push(`${String(h).padStart(2, '0')}:00`);
                timeOptions.push(`${String(h).padStart(2, '0')}:30`);
              }
              return (
                <div key={slot.dayOfWeek} className="flex items-center gap-3 py-2 px-3 rounded-lg bg-stone-50 dark:bg-stone-800/50">
                  <span className="text-sm font-medium text-stone-900 dark:text-stone-100 w-24 shrink-0">{dayNames[slot.dayOfWeek]}</span>
                  <button
                    type="button"
                    onClick={() => {
                      setScheduleSlots((prev) => prev.map((s, i) => i === idx ? { ...s, enabled: !s.enabled } : s));
                    }}
                    className={`w-12 h-6 rounded-full transition-all duration-300 relative shrink-0 ${slot.enabled ? 'bg-emerald-500' : 'bg-stone-300 dark:bg-stone-600 border border-stone-300 dark:border-stone-600'}`}
                  >
                    <span className={`absolute top-1 w-4 h-4 rounded-full bg-white shadow-sm transition-all duration-300 ${slot.enabled ? 'left-7' : 'left-1'}`} />
                  </button>
                  {slot.enabled && (
                    <>
                      <select
                        value={slot.startTime}
                        onChange={(e) => {
                          setScheduleSlots((prev) => prev.map((s, i) => i === idx ? { ...s, startTime: e.target.value } : s));
                        }}
                        className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-2 py-1 text-sm text-stone-900 dark:text-stone-100"
                      >
                        {timeOptions.map((t) => <option key={t} value={t}>{t}</option>)}
                      </select>
                      <span className="text-stone-500 dark:text-stone-400 text-sm">-</span>
                      <select
                        value={slot.endTime}
                        onChange={(e) => {
                          setScheduleSlots((prev) => prev.map((s, i) => i === idx ? { ...s, endTime: e.target.value } : s));
                        }}
                        className="bg-white dark:bg-stone-800 border border-stone-300 dark:border-stone-700 rounded-lg px-2 py-1 text-sm text-stone-900 dark:text-stone-100"
                      >
                        {timeOptions.map((t) => <option key={t} value={t}>{t}</option>)}
                      </select>
                    </>
                  )}
                </div>
              );
            })}
          </div>

          {scheduleSuccess && (
            <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm mt-4">
              {scheduleSuccess}
            </div>
          )}

          <Button
            variant="primary"
            className="w-full mt-4"
            loading={scheduleLoading}
            disabled={scheduleLoading}
            onClick={async () => {
              setScheduleLoading(true);
              const enabledSlots = scheduleSlots
                .filter((s) => s.enabled)
                .map(({ dayOfWeek, startTime, endTime }) => ({ dayOfWeek, startTime, endTime }));
              try {
                await api.auth.updateProfile({ availabilitySchedule: JSON.stringify(enabledSlots) });
                setScheduleSuccess(t('settings.profileUpdated'));
                setTimeout(() => setScheduleSuccess(''), 3000);
              } catch { /* ignore */ }
              setScheduleLoading(false);
            }}
          >
            {t('settings.save')}
          </Button>
        </GlassCard>
      )}

      {/* Section 2: Password */}
      <GlassCard hover={false} className="p-6 mb-6">
        <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-6">
          {t('settings.changePassword')}
        </h2>

        <form onSubmit={handlePasswordChange} className="flex flex-col gap-5">
          <Input
            label={t('settings.currentPassword')}
            type="password"
            value={currentPassword}
            onChange={(e) => setCurrentPassword(e.target.value)}
            required
          />
          <Input
            label={t('settings.newPassword')}
            type="password"
            value={newPassword}
            onChange={(e) => setNewPassword(e.target.value)}
            required
          />
          <Input
            label={t('settings.confirmPassword')}
            type="password"
            value={confirmPassword}
            onChange={(e) => setConfirmPassword(e.target.value)}
            required
          />

          {passwordError && (
            <div className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
              {passwordError}
            </div>
          )}

          {passwordSuccess && (
            <div className="p-3 rounded-lg bg-green-50 dark:bg-green-500/10 border border-green-200 dark:border-green-500/30 text-green-600 dark:text-green-400 text-sm">
              {passwordSuccess}
            </div>
          )}

          <Button
            type="submit"
            variant="primary"
            className="w-full"
            loading={passwordLoading}
            disabled={passwordLoading}
          >
            {t('settings.changePasswordBtn')}
          </Button>
        </form>
      </GlassCard>

      {/* Section 3: Account Info */}
      <GlassCard hover={false} className="p-6">
        <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-4">
          {t('settings.accountInfo')}
        </h2>
        <div className="flex flex-col gap-3">
          <div className="flex items-center justify-between">
            <span className="text-stone-500 dark:text-stone-400 text-sm">{t('settings.role')}</span>
            <span className="text-stone-900 dark:text-stone-100 text-sm font-medium">
              {user.role === UserRole.Customer ? t('settings.roleCustomer') : t('settings.roleCraftsman')}
            </span>
          </div>
          <div className="flex items-center justify-between">
            <span className="text-stone-500 dark:text-stone-400 text-sm">{t('settings.userId')}</span>
            <span className="text-stone-400 dark:text-stone-500 text-xs font-mono">{user.userId}</span>
          </div>
        </div>
      </GlassCard>
    </div>
  );
}
