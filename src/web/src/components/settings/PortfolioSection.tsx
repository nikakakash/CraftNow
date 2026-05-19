'use client';

import { useState } from 'react';
import { useLanguage } from '@/lib/i18n';
import { imageUrl } from '@/lib/utils';
import { api } from '@/lib/api';
import { GlassCard } from '@/components/ui/GlassCard';
import { ImageUpload } from '@/components/ui/ImageUpload';
import { Button } from '@/components/ui/Button';
import { CheckCircle } from 'lucide-react';

interface PortfolioSectionProps {
  /** Current portfolio URLs. Parent owns this so ProfileSection can persist it. */
  urls: string[];
  onChange: (next: string[]) => void;
}

export function PortfolioSection({ urls, onChange }: PortfolioSectionProps) {
  const { t } = useLanguage();
  const [loading, setLoading] = useState(false);
  const [success, setSuccess] = useState('');
  const [error, setError] = useState('');

  const handleSave = async () => {
    setLoading(true);
    setError('');
    setSuccess('');
    try {
      await api.auth.updateProfile({ portfolioUrls: urls });
      setSuccess(t('settings.portfolioSaved'));
      setTimeout(() => setSuccess(''), 3000);
    } catch {
      setError(t('common.errorOccurred'));
    } finally {
      setLoading(false);
    }
  };

  return (
    <GlassCard hover={false} className="p-6 mb-6">
      <h2 className="text-xl font-semibold text-stone-900 dark:text-stone-100 mb-2">
        {t('settings.portfolio')}
      </h2>
      <p className="text-stone-500 dark:text-stone-400 text-sm mb-4">{t('settings.portfolioDesc')}</p>

      {urls.length > 0 && (
        <div className="grid grid-cols-3 sm:grid-cols-5 gap-3 mb-4">
          {urls.map((url, i) => (
            <div
              key={i}
              className="relative aspect-square rounded-xl overflow-hidden border border-stone-300 dark:border-stone-700 bg-white dark:bg-stone-800"
            >
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img src={imageUrl(url)} alt="" className="w-full h-full object-cover" />
              <button
                type="button"
                onClick={() => onChange(urls.filter((_, idx) => idx !== i))}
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
        onMultiUpload={(added) => onChange([...urls, ...added.filter((u) => !urls.includes(u))])}
        type="portfolio"
        maxFiles={10}
      />

      {error && (
        <div role="alert" className="mt-4 p-3 rounded-lg bg-red-50 dark:bg-red-900/20 border border-red-200 dark:border-red-800 text-red-700 dark:text-red-300 text-sm">
          {error}
        </div>
      )}

      {success && (
        <div className="mt-4 p-3 rounded-lg bg-green-50 dark:bg-green-900/20 border border-green-200 dark:border-green-800 text-green-700 dark:text-green-300 text-sm flex items-center gap-2">
          <CheckCircle className="w-4 h-4" />
          {success}
        </div>
      )}

      <Button
        variant="primary"
        className="w-full mt-4"
        onClick={handleSave}
        disabled={loading}
      >
        {loading ? t('common.saving') || 'Saving...' : t('settings.portfolioSave')}
      </Button>
    </GlassCard>
  );
}
