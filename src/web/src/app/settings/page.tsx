'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { UserRole, TradeType } from '@/lib/types';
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
    }
  }, [user]);

  if (authLoading) {
    return (
      <div className="min-h-screen page-glow flex items-center justify-center">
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
    <div className="page-glow min-h-screen py-8 px-4 max-w-2xl mx-auto">
      <h1 className="text-3xl font-bold mb-2 gradient-text animate-fade-in">
        {t('settings.title')}
      </h1>
      <p className="text-slate-400 mb-8 animate-fade-in stagger-1">
        {t('settings.subtitle')}
      </p>

      {/* Section 1: Profile */}
      <GlassCard hover={false} className="p-6 mb-6">
        <h2 className="text-xl font-semibold text-white mb-6">
          {t('settings.profile')}
        </h2>

        <form onSubmit={handleProfileSave} className="flex flex-col gap-5">
          <div className="flex flex-col items-center gap-2">
            <ImageUpload
              onUpload={(url) => { setProfilePhotoUrl(url); updateProfilePhoto(url); }}
              type="profiles"
              currentImage={profilePhotoUrl || undefined}
            />
            <span className="text-slate-500 text-xs">{t('settings.profilePhoto')}</span>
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
                <label className="block text-sm text-slate-400 mb-2">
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
                            ? 'border-amber-500/50 bg-amber-500/10 text-amber-400'
                            : 'border-navy-700 bg-navy-800 text-slate-400 hover:border-amber-500/30'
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
            <div className="p-3 rounded-lg bg-red-500/10 border border-red-500/20 text-red-400 text-sm">
              {profileError}
            </div>
          )}

          {profileSuccess && (
            <div className="p-3 rounded-lg bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 text-sm">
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

      {/* Section 2: Password */}
      <GlassCard hover={false} className="p-6 mb-6">
        <h2 className="text-xl font-semibold text-white mb-6">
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
            <div className="p-3 rounded-lg bg-red-500/10 border border-red-500/20 text-red-400 text-sm">
              {passwordError}
            </div>
          )}

          {passwordSuccess && (
            <div className="p-3 rounded-lg bg-emerald-500/10 border border-emerald-500/20 text-emerald-400 text-sm">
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
        <h2 className="text-xl font-semibold text-white mb-4">
          {t('settings.accountInfo')}
        </h2>
        <div className="flex flex-col gap-3">
          <div className="flex items-center justify-between">
            <span className="text-slate-400 text-sm">{t('settings.role')}</span>
            <span className="text-white text-sm font-medium">
              {user.role === UserRole.Customer ? t('settings.roleCustomer') : t('settings.roleCraftsman')}
            </span>
          </div>
          <div className="flex items-center justify-between">
            <span className="text-slate-400 text-sm">{t('settings.userId')}</span>
            <span className="text-slate-500 text-xs font-mono">{user.userId}</span>
          </div>
        </div>
      </GlassCard>
    </div>
  );
}
