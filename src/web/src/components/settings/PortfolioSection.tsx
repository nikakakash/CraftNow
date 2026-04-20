'use client';

import { useLanguage } from '@/lib/i18n';
import { imageUrl } from '@/lib/utils';
import { GlassCard } from '@/components/ui/GlassCard';
import { ImageUpload } from '@/components/ui/ImageUpload';

interface PortfolioSectionProps {
  /** Current portfolio URLs. Parent owns this so ProfileSection can persist it. */
  urls: string[];
  onChange: (next: string[]) => void;
}

export function PortfolioSection({ urls, onChange }: PortfolioSectionProps) {
  const { t } = useLanguage();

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
    </GlassCard>
  );
}
