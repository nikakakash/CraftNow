'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
import { dateToIso, imageUrl } from '@/lib/utils';
import { TradeType, UserRole, UrgencyLevel } from '@/lib/types';
import { ALL_TRADES, TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import { GlassCard } from '@/components/ui/GlassCard';
import { Textarea } from '@/components/ui/Textarea';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { Spinner } from '@/components/ui/Spinner';
import { ImageUpload } from '@/components/ui/ImageUpload';

export default function NewJobPage() {
  const router = useRouter();
  const { user, isLoading: authLoading } = useAuth();
  const { t } = useLanguage();

  const URGENCY_OPTIONS: { value: UrgencyLevel; labelKey: string; color: string }[] = [
    {
      value: UrgencyLevel.Flexible,
      labelKey: 'urgency.flexible',
      color: 'border-stone-300 bg-stone-50 text-stone-500',
    },
    {
      value: UrgencyLevel.Within3Days,
      labelKey: 'urgency.within3days',
      color: 'border-amber-300 bg-amber-50 text-amber-600',
    },
    {
      value: UrgencyLevel.Urgent,
      labelKey: 'urgency.urgent',
      color: 'border-red-300 bg-red-50 text-red-600',
    },
  ];

  const [selectedTrade, setSelectedTrade] = useState<TradeType | null>(null);
  const [description, setDescription] = useState('');
  const [budget, setBudget] = useState('');
  const [address, setAddress] = useState('');
  const [urgency, setUrgency] = useState<UrgencyLevel>(UrgencyLevel.Flexible);
  const [contactPhone, setContactPhone] = useState('');
  const [preferredDate, setPreferredDate] = useState('');
  const [imageUrls, setImageUrls] = useState<string[]>([]);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState(false);

  useEffect(() => {
    if (!authLoading && !user) {
      router.push('/auth/login?redirect=/jobs/new');
    }
  }, [user, authLoading, router]);

  if (authLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  if (!user) {
    return null;
  }

  if (user.role !== UserRole.Customer) {
    return (
      <div className="min-h-screen flex items-center justify-center px-4">
        <GlassCard className="p-8 text-center max-w-md" hover={false}>
          <div className="text-5xl mb-4">{'\u26A0\uFE0F'}</div>
          <p className="text-stone-700 dark:text-stone-300 text-lg">
            {t('jobNew.onlyCustomers')}
          </p>
        </GlassCard>
      </div>
    );
  }

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedTrade) {
      setError(t('jobNew.selectTradeError'));
      return;
    }
    if (!address.trim()) {
      setError(t('jobNew.addressRequired'));
      return;
    }
    // Phone field stores 9 digits only (input strips everything else).
    // Reject anything shorter than the Georgian mobile-number length so we
    // don't silently send "+9955" to the API.
    if (contactPhone.length !== 9) {
      setError(t('jobNew.phoneRequired'));
      return;
    }
    setError('');
    setLoading(true);

    try {
      await api.jobs.create({
        tradeType: selectedTrade,
        description,
        budget: budget ? Number(budget) : undefined,
        address: address || undefined,
        preferredDate: dateToIso(preferredDate),
        urgency,
        // Prepend the country code at submit time — the input only collects
        // the local 9 digits. Matches the BookingForm submission shape.
        contactPhone: `+995${contactPhone}`,
        imageUrls: imageUrls.length > 0 ? imageUrls : undefined,
      });
      setSuccess(true);
      setTimeout(() => {
        router.push('/jobs');
      }, 2000);
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : t('jobNew.postFailed')
      );
    } finally {
      setLoading(false);
    }
  };

  if (success) {
    return (
      <div className="min-h-screen flex items-center justify-center px-4">
        <GlassCard className="p-8 text-center max-w-md" hover={false}>
          <div className="text-5xl mb-4">{'\u2705'}</div>
          <h2 className="text-xl font-bold text-stone-900 dark:text-stone-100 mb-2">
            {t('jobNew.successTitle')}
          </h2>
          <p className="text-stone-500 dark:text-stone-400 text-sm">
            {t('jobNew.successRedirect')}
          </p>
        </GlassCard>
      </div>
    );
  }

  return (
    <div className="min-h-screen py-8 px-4">
      <div className="max-w-2xl mx-auto">
        {/* Header */}
        <div className="mb-8">
          <h1 className="text-3xl font-extrabold text-stone-900 dark:text-stone-100">
            {t('jobNew.title')}
          </h1>
          <p className="text-stone-500 dark:text-stone-400 mt-1">
            {t('jobNew.subtitle')}
          </p>
        </div>

        {/* Error */}
        {error && (
          <div role="alert" className="mb-6 p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
            {error}
          </div>
        )}

        {/* Form */}
        <GlassCard className="p-8" hover={false}>
          <form onSubmit={handleSubmit} className="flex flex-col gap-6">
            {/* Trade selection */}
            <div>
              <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-3">
                {t('jobNew.selectTrade')}
              </label>
              <div className="grid grid-cols-2 sm:grid-cols-3 gap-2 sm:gap-3">
                {ALL_TRADES.map((trade) => {
                  const isSelected = selectedTrade === trade;
                  return (
                    <button
                      key={trade}
                      type="button"
                      onClick={() => setSelectedTrade(trade)}
                      className={`p-4 rounded-xl border text-center transition-all duration-300 ${
                        isSelected
                          ? 'border-amber-500/50 bg-amber-500/10 text-amber-600 dark:text-amber-400 shadow-[0_0_15px_rgba(245,158,11,0.1)]'
                          : 'border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-stone-500 dark:text-stone-400 hover:border-amber-500/30'
                      }`}
                    >
                      <span className="text-2xl block mb-1">
                        {TRADE_ICONS[trade]}
                      </span>
                      <span className="text-sm font-medium">
                        {t(`trades.${TRADE_KEYS[trade]}`)}
                      </span>
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Description */}
            <Textarea
              label={t('jobNew.description')}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder={t('jobNew.descriptionPlaceholder')}
              required
            />

            {/* Photos */}
            <div>
              <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-3">
                {t('jobNew.photos')}
              </label>
              <ImageUpload
                multiple
                onUpload={(url) => setImageUrls((prev) => [...prev, url])}
                onMultiUpload={(urls) => setImageUrls((prev) => [...prev, ...urls])}
                type="jobs"
                maxFiles={5}
              />
              {imageUrls.length > 0 && (
                <div className="flex flex-wrap gap-2 mt-3">
                  {imageUrls.map((url, i) => (
                    <div key={i} className="relative group">
                      {/* eslint-disable-next-line @next/next/no-img-element */}
                      <img
                        src={imageUrl(url)}
                        alt={`upload-${i}`}
                        className="w-16 h-16 object-cover rounded-lg border border-[#e8e2d6]"
                      />
                      <button
                        type="button"
                        onClick={() => setImageUrls((prev) => prev.filter((_, idx) => idx !== i))}
                        className="absolute -top-1.5 -right-1.5 w-5 h-5 bg-red-500 rounded-full text-white text-xs flex items-center justify-center opacity-0 group-hover:opacity-100 transition-opacity"
                      >
                        x
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </div>

            {/* Address (required) */}
            <Input
              label={`${t('jobNew.address')} *`}
              value={address}
              onChange={(e) => setAddress(e.target.value)}
              placeholder={t('jobNew.addressPlaceholder')}
              required
            />

            {/* Preferred Date & Time */}
            <div>
              <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
                {t('common.preferredDate')}
              </label>
              <div className="grid grid-cols-2 gap-3">
                <input
                  type="date"
                  value={preferredDate.split('T')[0] || ''}
                  onChange={(e) => {
                    const time = preferredDate.split('T')[1] || '10:00';
                    setPreferredDate(e.target.value ? `${e.target.value}T${time}` : '');
                  }}
                  min={new Date().toISOString().split('T')[0]}
                  className="w-full px-4 py-3 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-xl text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all duration-300"
                />
                <input
                  type="time"
                  value={preferredDate.split('T')[1] || ''}
                  onChange={(e) => {
                    const date = preferredDate.split('T')[0] || new Date().toISOString().split('T')[0];
                    setPreferredDate(e.target.value ? `${date}T${e.target.value}` : preferredDate);
                  }}
                  className="w-full px-4 py-3 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-xl text-stone-900 dark:text-stone-100 focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all duration-300"
                />
              </div>
            </div>

            {/* Urgency */}
            <div>
              <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-3">
                {t('jobNew.urgencyLabel')}
              </label>
              <div className="grid grid-cols-2 sm:grid-cols-3 gap-2 sm:gap-3">
                {URGENCY_OPTIONS.map((opt) => {
                  const isSelected = urgency === opt.value;
                  return (
                    <button
                      key={opt.value}
                      type="button"
                      onClick={() => setUrgency(opt.value)}
                      className={`p-3 rounded-xl border text-center text-sm font-medium transition-all duration-300 ${
                        isSelected
                          ? `${opt.color} shadow-lg`
                          : 'border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800 text-stone-500 dark:text-stone-400 hover:border-stone-400'
                      }`}
                    >
                      {t(opt.labelKey)}
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Contact phone — digits-only, +995 prefix is rendered as a
                non-editable adornment so the user only types the local part.
                Mirrors BookingForm's contact-phone field (M16 alignment):
                strip non-digits + cap at 9 chars (Georgian phone length).
                The `+995` is prepended at submit time before sending to the API. */}
            <div>
              <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-1.5">
                {t('jobNew.contactPhone')} *
              </label>
              <div className="flex items-center gap-2">
                <span className="text-stone-500 text-sm shrink-0">+995</span>
                <input
                  type="tel"
                  inputMode="numeric"
                  value={contactPhone}
                  onChange={(e) => setContactPhone(e.target.value.replace(/\D/g, '').slice(0, 9))}
                  placeholder="5XX XXX XXX"
                  required
                  className="w-full px-4 py-2.5 bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-[10px] text-stone-900 dark:text-stone-100 placeholder-stone-400 text-sm focus:outline-none focus:border-amber-500 focus:ring-[3px] focus:ring-amber-500/15 transition-all"
                />
              </div>
            </div>

            {/* Budget */}
            <Input
              label={t('jobNew.budgetLabel')}
              type="number"
              value={budget}
              onChange={(e) => setBudget(e.target.value)}
              placeholder={t('jobNew.budgetPlaceholder')}
              min="0"
              step="0.01"
            />

            {/* Submit */}
            <Button
              type="submit"
              variant="primary"
              className="w-full"
              disabled={loading}
              loading={loading}
            >
              {loading
                ? t('common.loading')
                : t('jobNew.submit')}
            </Button>
          </form>
        </GlassCard>
      </div>
    </div>
  );
}
