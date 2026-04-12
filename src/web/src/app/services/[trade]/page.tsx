'use client';

import { useState, useRef, useEffect } from 'react';
import Link from 'next/link';
import { useParams } from 'next/navigation';
import { TradeType } from '@/lib/types';
import { TRADE_ICONS, TRADE_KEYS } from '@/lib/constants';
import {
  SUBCATEGORIES,
  TRADE_SLUGS,
  type SubCategory,
} from '@/lib/subcategories';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { ServiceRequestForm } from '@/components/services/ServiceRequestForm';

export default function TradeServicesPage() {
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
      <div className="page-glow min-h-screen flex items-center justify-center">
        <div className="text-center">
          <h1 className="text-6xl font-extrabold gradient-text mb-4">404</h1>
          <p className="text-slate-400 text-lg mb-6">
            {t('services.serviceNotFound')}
          </p>
          <Link
            href="/services"
            className="text-amber-400 hover:text-amber-300 transition-colors"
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
    <div className="page-glow min-h-screen py-8 px-4 max-w-6xl mx-auto">
      {/* Breadcrumb */}
      <nav className="flex items-center gap-2 text-sm text-slate-400 mb-6">
        <Link href="/" className="hover:text-white transition-colors">
          {t('nav.home')}
        </Link>
        <span>{'>'}</span>
        <Link href="/services" className="hover:text-white transition-colors">
          {t('nav.services')}
        </Link>
        <span>{'>'}</span>
        <span className="text-slate-300">{tradeName}</span>
      </nav>

      {/* Title + SEO Description */}
      <div className="mb-8">
        <h1 className="text-3xl font-bold text-white">
          {tradeIcon} {t(`tradeDescriptions.${TRADE_KEYS[tradeType]}.title`)}
        </h1>
        <p className="text-slate-300 mt-3 max-w-3xl leading-relaxed">
          {t(`tradeDescriptions.${TRADE_KEYS[tradeType]}.description`)}
        </p>
        <p className="text-slate-400 mt-4 text-sm font-medium">
          {t('services.selectService')}
        </p>
      </div>

      {/* Sub-category grid */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4 mt-8">
        {subcategories.map((sub) => {
          const isSelected = selectedSub?.id === sub.id;
          return (
            <div
              key={sub.id}
              onClick={() => handleSubSelect(sub)}
              className={`glass transition-all duration-300 cursor-pointer p-6 text-center hover:scale-[1.02] bg-gradient-to-br ${sub.gradient} ${
                isSelected
                  ? 'border-amber-500/60 shadow-[0_0_20px_rgba(245,158,11,0.15)]'
                  : 'hover:border-amber-500/30'
              }`}
            >
              <span className="text-4xl block mb-3">{sub.icon}</span>
              <span className="text-sm font-medium text-white block">{t(sub.nameKey)}</span>
              <span className="text-xs text-slate-400 mt-1.5 block leading-relaxed">
                {t(`subDescriptions.${TRADE_KEYS[tradeType]}.${sub.nameKey.split('.').pop()}`)}
              </span>
            </div>
          );
        })}
      </div>

      {/* Form section */}
      {showForm && selectedSub && (
        <div ref={formRef} className="mt-10 animate-slide-up">
          <GlassCard hover={false} className="p-6 md:p-8">
            {/* Header */}
            <div className="flex items-center justify-between mb-6">
              <h2 className="text-lg font-semibold text-white">
                {'📋'} {t(selectedSub.nameKey)}
              </h2>
              <button
                type="button"
                onClick={handleDeselect}
                className="text-amber-400 hover:text-amber-300 text-sm transition-colors"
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
