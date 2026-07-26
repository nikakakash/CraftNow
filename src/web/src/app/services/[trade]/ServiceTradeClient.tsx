'use client';

import { useState, useRef, useEffect } from 'react';
import Link from 'next/link';
import { useParams } from 'next/navigation';
import { TradeType } from '@/lib/types';
import { TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import {
  SUBCATEGORIES,
  TRADE_SLUGS,
  formatSubPrice,
  type SubCategory,
} from '@/lib/subcategories';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { ServiceRequestForm } from '@/components/services/ServiceRequestForm';

export default function ServiceTradeClient() {
  const params = useParams();
  const slug = params.trade as string;
  const tradeType = TRADE_SLUGS[slug];
  const { t } = useLanguage();

  const [selectedSub, setSelectedSub] = useState<SubCategory | null>(null);
  const [showForm, setShowForm] = useState(false);
  const formRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (showForm && formRef.current) {
      formRef.current.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
  }, [showForm, selectedSub]);

  // Invalid slug - show 404
  if (!tradeType) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <div className="text-center">
          <h1 className="text-6xl font-extrabold text-stone-900 dark:text-stone-100 mb-4">404</h1>
          <p className="text-stone-500 dark:text-stone-400 text-lg mb-6">
            {t('services.serviceNotFound')}
          </p>
          <Link
            href="/services"
            className="text-amber-600 dark:text-amber-400 hover:text-amber-500 transition-colors"
          >
            {t('services.backToServices')}
          </Link>
        </div>
      </div>
    );
  }

  const subcategories = SUBCATEGORIES[tradeType];
  const tradeName = t(`trades.${TRADE_KEYS[tradeType]}`);
  const tradeIcon = TRADE_ICONS[tradeType];

  const handleSubSelect = (sub: SubCategory) => {
    setSelectedSub(sub);
    setShowForm(true);
  };

  const handleDeselect = () => {
    setSelectedSub(null);
    setShowForm(false);
  };

  return (
    <div className="min-h-screen py-8 px-4 max-w-6xl mx-auto">
      {/* Breadcrumb */}
      <nav className="flex items-center gap-2 text-sm text-stone-500 dark:text-stone-400 mb-6">
        <Link href="/" className="hover:text-stone-900 dark:hover:text-stone-100 transition-colors">
          {t('nav.home')}
        </Link>
        <span>{'>'}</span>
        <Link href="/services" className="hover:text-stone-900 dark:hover:text-stone-100 transition-colors">
          {t('nav.services')}
        </Link>
        <span>{'>'}</span>
        <span className="text-stone-700 dark:text-stone-300">{tradeName}</span>
      </nav>

      {/* Title + SEO Description */}
      <div className="mb-8">
        <h1 className="text-3xl font-bold text-stone-900 dark:text-stone-100">
          {tradeIcon} {t(`tradeDescriptions.${TRADE_KEYS[tradeType]}.title`)}
        </h1>
        <p className="text-stone-700 dark:text-stone-300 mt-3 max-w-3xl leading-relaxed">
          {t(`tradeDescriptions.${TRADE_KEYS[tradeType]}.description`)}
        </p>
        <p className="text-stone-500 dark:text-stone-400 mt-4 text-sm font-medium">
          {t('services.selectService')}
        </p>
      </div>

      {/* Sub-category grid */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4 mt-8">
        {subcategories.map((sub) => {
          const isSelected = selectedSub?.id === sub.id;
          return (
            <button
              key={sub.id}
              type="button"
              onClick={() => handleSubSelect(sub)}
              aria-pressed={isSelected}
              className={`w-full bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none transition-all duration-300 cursor-pointer p-6 text-center hover:scale-[1.02] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-amber-500 focus-visible:ring-offset-2 ${
                isSelected
                  ? 'border-amber-500 shadow-[0_0_20px_rgba(245,158,11,0.15)]'
                  : 'hover:border-amber-500/30'
              }`}
            >
              <span className="text-4xl block mb-3">{sub.icon}</span>
              <span className="text-sm font-medium text-stone-900 dark:text-stone-100 block">{t(sub.nameKey)}</span>
              <span className="text-xs text-stone-500 dark:text-stone-400 mt-1.5 block leading-relaxed">
                {t(`subDescriptions.${TRADE_KEYS[tradeType]}.${sub.nameKey.split('.').pop()}`)}
              </span>
              {sub.priceRange && (
                <span className="text-xs text-amber-600 dark:text-amber-400 mt-1.5 block font-semibold">
                  {formatSubPrice(sub.priceRange)}
                </span>
              )}
            </button>
          );
        })}
      </div>

      {/* Form section */}
      {showForm && selectedSub && (
        <div ref={formRef} className="mt-10 animate-slide-up">
          <GlassCard hover={false} className="p-6 md:p-8">
            {/* Header */}
            <div className="flex items-center justify-between mb-6">
              <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100">
                {'📋'} {t(selectedSub.nameKey)}
              </h2>
              <button
                type="button"
                onClick={handleDeselect}
                className="text-amber-600 dark:text-amber-400 hover:text-amber-500 text-sm transition-colors"
              >
                {t('services.changeService')}
              </button>
            </div>

            {/* Form */}
            <ServiceRequestForm
              tradeType={tradeType}
              subCategoryName={t(selectedSub.nameKey)}
            />
          </GlassCard>
        </div>
      )}
    </div>
  );
}
