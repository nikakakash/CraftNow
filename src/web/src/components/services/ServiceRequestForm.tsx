'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { TradeType, UrgencyLevel } from '@/lib/types';
import { api } from '@/lib/api';
import { useAuth } from '@/lib/auth-context';
import { useLanguage } from '@/lib/i18n';
import { TRADE_TO_SLUG } from '@/lib/subcategories';
import { GlassCard } from '@/components/ui/GlassCard';
import { Button } from '@/components/ui/Button';
import { ImageUpload } from '@/components/ui/ImageUpload';

interface ServiceRequestFormProps {
  tradeType: TradeType;
  subCategoryName: string;
  onSuccess?: () => void;
}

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
        preferredDate: preferredDate || undefined,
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
      <div className="glass p-8 text-center border-emerald-500/30 bg-emerald-500/10">
        <div className="text-4xl mb-4">{'✅'}</div>
        <p className="text-emerald-400 text-lg font-medium">
          {t('services.requestSuccess')}
        </p>
      </div>
    );
  }

  return (
    <form onSubmit={handleSubmit} className="space-y-5">
      {!user && (
        <div>
          <label className="block text-sm font-medium text-slate-300 mb-1.5">
            {t('services.fullName')} <span className="text-red-400">*</span>
          </label>
          <input
            type="text"
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            required
            className="w-full px-4 py-3 bg-navy-800/50 border border-navy-600 rounded-xl text-white placeholder-slate-500 focus:border-amber-500/50 focus:outline-none transition-colors"
            placeholder={t('services.fullNamePlaceholder')}
          />
        </div>
      )}

      {!user && (
        <div>
          <label className="block text-sm font-medium text-slate-300 mb-1.5">
            {t('booking.contactPhone')} <span className="text-red-400">*</span>
          </label>
          <div className="flex">
            <span className="inline-flex items-center px-3 bg-navy-700/50 border border-r-0 border-navy-600 rounded-l-xl text-slate-400 text-sm">
              +995
            </span>
            <input
              type="tel"
              value={phone}
              onChange={(e) => setPhone(e.target.value)}
              required
              className="flex-1 px-4 py-3 bg-navy-800/50 border border-navy-600 rounded-r-xl text-white placeholder-slate-500 focus:border-amber-500/50 focus:outline-none transition-colors"
              placeholder="5XX XXX XXX"
            />
          </div>
        </div>
      )}

      <div>
        <label className="block text-sm font-medium text-slate-300 mb-1.5">
          {t('services.problemDescription')} <span className="text-red-400">*</span>
        </label>
        <textarea
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          required
          rows={4}
          className="w-full px-4 py-3 bg-navy-800/50 border border-navy-600 rounded-xl text-white placeholder-slate-500 focus:border-amber-500/50 focus:outline-none transition-colors resize-none"
          placeholder={t('services.problemPlaceholder')}
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-slate-300 mb-1.5">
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
        <label className="block text-sm font-medium text-slate-300 mb-1.5">
          {t('common.address')} <span className="text-red-400">*</span>
        </label>
        <input
          type="text"
          value={address}
          onChange={(e) => setAddress(e.target.value)}
          required
          className="w-full px-4 py-3 bg-navy-800/50 border border-navy-600 rounded-xl text-white placeholder-slate-500 focus:border-amber-500/50 focus:outline-none transition-colors"
          placeholder="მაგ: ვაკე, ჭავჭავაძის 12"
        />
      </div>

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
            className="w-full px-4 py-3 bg-navy-800/50 border border-navy-600 rounded-xl text-white focus:border-amber-500/50 focus:outline-none transition-colors"
          />
          <input
            type="time"
            value={preferredDate.split('T')[1] || ''}
            onChange={(e) => {
              const date = preferredDate.split('T')[0] || new Date().toISOString().split('T')[0];
              setPreferredDate(e.target.value ? `${date}T${e.target.value}` : preferredDate);
            }}
            className="w-full px-4 py-3 bg-navy-800/50 border border-navy-600 rounded-xl text-white focus:border-amber-500/50 focus:outline-none transition-colors"
          />
        </div>
      </div>

      {error && (
        <div className="p-3 bg-red-500/10 border border-red-500/30 rounded-xl text-red-400 text-sm">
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
