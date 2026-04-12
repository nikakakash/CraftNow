'use client';

import { useState, useEffect } from 'react';
import { useRouter } from 'next/navigation';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { api } from '@/lib/api';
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
      color: 'border-slate-500/50 bg-slate-500/10 text-slate-400',
    },
    {
      value: UrgencyLevel.Within3Days,
      labelKey: 'urgency.within3days',
      color: 'border-amber-500/50 bg-amber-500/10 text-amber-400',
    },
    {
      value: UrgencyLevel.Urgent,
      labelKey: 'urgency.urgent',
      color: 'border-red-500/50 bg-red-500/10 text-red-400',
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
      <div className="min-h-screen page-glow flex items-center justify-center">
        <Spinner size="lg" />
      </div>
    );
  }

  if (!user) {
    return null;
  }

  if (user.role !== UserRole.Customer) {
    return (
      <div className="min-h-screen page-glow flex items-center justify-center px-4">
        <GlassCard className="p-8 text-center max-w-md" hover={false}>
          <div className="text-5xl mb-4">{'\u26A0\uFE0F'}</div>
          <p className="text-slate-300 text-lg">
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
    if (!contactPhone.trim()) {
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
        preferredDate: preferredDate || undefined,
        urgency,
        contactPhone: contactPhone || undefined,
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
      <div className="min-h-screen page-glow flex items-center justify-center px-4">
        <GlassCard className="p-8 text-center max-w-md" hover={false}>
          <div className="text-5xl mb-4">{'\u2705'}</div>
          <h2 className="text-xl font-bold text-white mb-2">
            {t('jobNew.successTitle')}
          </h2>
          <p className="text-slate-400 text-sm">
            {t('jobNew.successRedirect')}
          </p>
        </GlassCard>
      </div>
    );
  }

  return (
    <div className="min-h-screen page-glow py-8 px-4">
      <div className="max-w-2xl mx-auto">
        {/* Header */}
        <div className="mb-8">
          <h1 className="text-3xl font-bold gradient-text">
            {t('jobNew.title')}
          </h1>
          <p className="text-slate-400 mt-1">
            {t('jobNew.subtitle')}
          </p>
        </div>

        {/* Error */}
        {error && (
          <div className="mb-6 p-3 rounded-lg bg-red-500/10 border border-red-500/20 text-red-400 text-sm">
            {error}
          </div>
        )}

        {/* Form */}
        <GlassCard className="p-8" hover={false}>
          <form onSubmit={handleSubmit} className="flex flex-col gap-6">
            {/* Trade selection */}
            <div>
              <label className="block text-sm font-medium text-slate-300 mb-3">
                {t('jobNew.selectTrade')}
              </label>
              <div className="grid grid-cols-3 gap-3">
                {ALL_TRADES.map((trade) => {
                  const isSelected = selectedTrade === trade;
                  return (
                    <button
                      key={trade}
                      type="button"
                      onClick={() => setSelectedTrade(trade)}
                      className={`p-4 rounded-xl border text-center transition-all duration-300 ${
                        isSelected
                          ? 'border-amber-500/50 bg-amber-500/10 text-amber-400 shadow-[0_0_15px_rgba(245,158,11,0.1)]'
                          : 'border-navy-700 bg-navy-800 text-slate-400 hover:border-amber-500/30'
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
              <label className="block text-sm font-medium text-slate-300 mb-3">
                {t('jobNew.photos')}
              </label>
              <ImageUpload
                onUpload={() => {}}
                multiple
                onMultiUpload={(urls) => setImageUrls(urls)}
                type="jobs"
                maxFiles={5}
              />
            </div>

            {/* Address (required) */}
            <Input
              label={`${t('jobNew.address')} *`}
              value={address}
              onChange={(e) => setAddress(e.target.value)}
              placeholder="მაგ: ვაკე, ჭავჭავაძის 12"
              required
            />

            {/* Preferred Date & Time */}
            <div>
              <label className="block text-sm font-medium text-slate-300 mb-1.5">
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
                  className="w-full px-4 py-3 bg-navy-800 border border-navy-600 rounded-xl text-slate-100 focus:outline-none focus:ring-2 focus:ring-amber-500/50 focus:border-amber-500 transition-all duration-300"
                />
                <input
                  type="time"
                  value={preferredDate.split('T')[1] || ''}
                  onChange={(e) => {
                    const date = preferredDate.split('T')[0] || new Date().toISOString().split('T')[0];
                    setPreferredDate(e.target.value ? `${date}T${e.target.value}` : preferredDate);
                  }}
                  className="w-full px-4 py-3 bg-navy-800 border border-navy-600 rounded-xl text-slate-100 focus:outline-none focus:ring-2 focus:ring-amber-500/50 focus:border-amber-500 transition-all duration-300"
                />
              </div>
            </div>

            {/* Urgency */}
            <div>
              <label className="block text-sm font-medium text-slate-300 mb-3">
                {t('jobNew.urgencyLabel')}
              </label>
              <div className="grid grid-cols-3 gap-3">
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
                          : 'border-navy-700 bg-navy-800 text-slate-400 hover:border-slate-500/30'
                      }`}
                    >
                      {t(opt.labelKey)}
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Contact phone */}
            <Input
              label={`${t('jobNew.contactPhone')} *`}
              value={contactPhone}
              onChange={(e) => setContactPhone(e.target.value)}
              placeholder="+995 5XX XXX XXX"
              required
            />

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
