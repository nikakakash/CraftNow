'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { TradeType, UrgencyLevel } from '@/lib/types';
import { api } from '@/lib/api';
import { dateToIso, imageUrl } from '@/lib/utils';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { TRADE_TO_SLUG } from '@/lib/subcategories';
import { Textarea } from '@/components/ui/Textarea';
import { Input } from '@/components/ui/Input';
import { Button } from '@/components/ui/Button';
import { ImageUpload } from '@/components/ui/ImageUpload';
import { CheckCircle } from 'lucide-react';

interface ServiceRequestFormProps {
  tradeType: TradeType;
  subCategoryName: string;
  onSuccess?: () => void;
}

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

export function ServiceRequestForm({
  tradeType,
  subCategoryName,
  onSuccess,
}: ServiceRequestFormProps) {
  const router = useRouter();
  const { user } = useAuth();
  const { t } = useLanguage();

  const [description, setDescription] = useState('');
  const [address, setAddress] = useState('');
  const [contactPhone, setContactPhone] = useState('');
  const [budget, setBudget] = useState('');
  const [urgency, setUrgency] = useState<UrgencyLevel>(UrgencyLevel.Flexible);
  const [preferredDate, setPreferredDate] = useState('');
  const [imageUrls, setImageUrls] = useState<string[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');

    if (!user) {
      router.push(`/auth/login?redirect=/services/${TRADE_TO_SLUG[tradeType]}`);
      return;
    }

    if (!description.trim() || !address.trim()) {
      setError(t('services.fillAllFields'));
      return;
    }
    if (contactPhone.length !== 9) {
      setError(t('jobNew.phoneRequired'));
      return;
    }

    setLoading(true);
    try {
      await api.jobs.create({
        tradeType,
        subCategory: subCategoryName,
        description: description.trim(),
        address: address.trim(),
        preferredDate: dateToIso(preferredDate),
        contactPhone: `+995${contactPhone}`,
        budget: budget ? Number(budget) : undefined,
        urgency,
        imageUrls: imageUrls.length > 0 ? imageUrls : undefined,
      });

      setSuccess(true);
      onSuccess?.();

      setTimeout(() => {
        router.push('/dashboard');
      }, 3000);
    } catch {
      setError(t('services.requestFailed'));
    } finally {
      setLoading(false);
    }
  };

  if (success) {
    return (
      <div className="p-8 text-center">
        <CheckCircle className="w-10 h-10 text-green-600 mx-auto mb-3" />
        <p className="text-green-600 text-lg font-medium">
          {t('services.requestSuccess')}
        </p>
      </div>
    );
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-6">
      {/* Description */}
      <Textarea
        label={`${t('services.problemDescription')} *`}
        value={description}
        onChange={(e) => setDescription(e.target.value)}
        placeholder={t('services.problemPlaceholder')}
        required
      />

      {/* Photos */}
      <div>
        <label className="block text-sm font-medium text-stone-700 dark:text-stone-300 mb-3">
          {t('common.photos')}
        </label>
        <ImageUpload
          multiple
          type="jobs"
          maxFiles={5}
          onUpload={(url) => setImageUrls((prev) => [...prev, url])}
          onMultiUpload={(urls) => setImageUrls((prev) => [...prev, ...urls])}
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

      {/* Address */}
      <Input
        label={`${t('common.address')} *`}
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

      {/* Contact Phone */}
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

      {/* Error */}
      {error && (
        <div role="alert" className="p-3 rounded-lg bg-red-50 dark:bg-red-500/10 border border-red-200 dark:border-red-500/30 text-red-600 dark:text-red-400 text-sm">
          {error}
        </div>
      )}

      {/* Submit */}
      <Button
        type="submit"
        variant="primary"
        className="w-full"
        disabled={loading}
        loading={loading}
      >
        {loading ? t('common.loading') : t('common.submit')}
      </Button>
    </form>
  );
}
