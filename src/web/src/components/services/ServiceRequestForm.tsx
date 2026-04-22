'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { TradeType, UrgencyLevel } from '@/lib/types';
import { api } from '@/lib/api';
import { dateToIso } from '@/lib/utils';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { TRADE_TO_SLUG } from '@/lib/subcategories';
import { Button } from '@/components/ui/Button';
import { ImageUpload } from '@/components/ui/ImageUpload';
import { CheckCircle } from 'lucide-react';

interface ServiceRequestFormProps {
  tradeType: TradeType;
  subCategoryName: string;
  onSuccess?: () => void;
}

const inputClass = "w-full px-4 py-2.5 bg-white border-[1.5px] border-stone-300 rounded-[10px] text-stone-900 placeholder-stone-400 focus:border-amber-500 focus:outline-none focus:ring-[3px] focus:ring-amber-500/15 transition-all";

export function ServiceRequestForm({
  tradeType,
  subCategoryName,
  onSuccess,
}: ServiceRequestFormProps) {
  const router = useRouter();
  const { user } = useAuth();
  const { t } = useLanguage();

  const [fullName, setFullName] = useState('');
  const [phone, setPhone] = useState('');
  const [description, setDescription] = useState('');
  const [address, setAddress] = useState('');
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
    if (!user && !phone.trim()) {
      setError(t('services.fillAllFields'));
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
        contactPhone: phone.trim() || undefined,
        imageUrls: imageUrls.length > 0 ? imageUrls : undefined,
        urgency: UrgencyLevel.Flexible,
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
      <div className="bg-green-50 border border-green-200 rounded-[14px] p-8 text-center">
        <CheckCircle className="w-10 h-10 text-green-600 mx-auto mb-3" />
        <p className="text-green-600 text-lg font-medium">
          {t('services.requestSuccess')}
        </p>
      </div>
    );
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-5">
      {!user && (
        <div>
          <label className="block text-sm font-medium text-stone-700 mb-1.5">
            {t('services.fullName')} <span className="text-red-500">*</span>
          </label>
          <input
            type="text"
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            required
            className={inputClass}
            placeholder={t('services.fullNamePlaceholder')}
          />
        </div>
      )}

      {!user && (
        <div>
          <label className="block text-sm font-medium text-stone-700 mb-1.5">
            {t('booking.contactPhone')} <span className="text-red-500">*</span>
          </label>
          <div className="flex">
            <span className="inline-flex items-center px-3 bg-stone-100 border border-r-0 border-stone-300 rounded-l-[10px] text-stone-500 text-sm">
              +995
            </span>
            <input
              type="tel"
              value={phone}
              onChange={(e) => setPhone(e.target.value)}
              required
              className="flex-1 px-4 py-2.5 bg-white border-[1.5px] border-stone-300 rounded-r-[10px] text-stone-900 placeholder-stone-400 focus:border-amber-500 focus:outline-none focus:ring-[3px] focus:ring-amber-500/15 transition-all"
              placeholder="5XX XXX XXX"
            />
          </div>
        </div>
      )}

      <div>
        <label className="block text-sm font-medium text-stone-700 mb-1.5">
          {t('services.problemDescription')} <span className="text-red-500">*</span>
        </label>
        <textarea
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          required
          rows={4}
          className={`${inputClass} resize-none`}
          placeholder={t('services.problemPlaceholder')}
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-stone-700 mb-1.5">
          {t('common.photos')}
        </label>
        <ImageUpload
          multiple
          type="jobs"
          maxFiles={5}
          onUpload={() => {}}
          onMultiUpload={(urls) => setImageUrls(urls)}
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-stone-700 mb-1.5">
          {t('common.address')} <span className="text-red-500">*</span>
        </label>
        <input
          type="text"
          value={address}
          onChange={(e) => setAddress(e.target.value)}
          required
          className={inputClass}
          placeholder={t('jobNew.addressPlaceholder')}
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-stone-700 mb-1.5">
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
            className={inputClass}
          />
          <input
            type="time"
            value={preferredDate.split('T')[1] || ''}
            onChange={(e) => {
              const date = preferredDate.split('T')[0] || new Date().toISOString().split('T')[0];
              setPreferredDate(e.target.value ? `${date}T${e.target.value}` : preferredDate);
            }}
            className={inputClass}
          />
        </div>
      </div>

      {error && (
        <div className="p-3 bg-red-50 border border-red-200 rounded-[10px] text-red-600 text-sm">
          {error}
        </div>
      )}

      <Button
        type="submit"
        size="lg"
        loading={loading}
        className="w-full"
      >
        {user ? t('common.submit') : t('services.submitAndLogin')}
      </Button>
    </form>
  );
}
