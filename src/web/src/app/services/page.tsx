'use client';

import Link from 'next/link';

import { TRADE_ICONS, TRADE_KEYS, ALL_TRADES } from '@/lib/constants';
import { SUBCATEGORIES, TRADE_TO_SLUG, TRADE_HERO_GRADIENTS } from '@/lib/subcategories';
import { useLanguage } from '@/lib/i18n';

export default function ServicesPage() {
  const { t } = useLanguage();

  return (
    <div className="page-glow min-h-screen py-12 px-4">
      <div className="max-w-5xl mx-auto">
        {/* Header */}
        <div className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl font-extrabold">
            <span className="gradient-text">{t('services.title')}</span>
          </h1>
          <p className="text-slate-400 mt-4 text-lg">
            {t('services.subtitle')}
          </p>
        </div>

        {/* Trade cards grid */}
        <div className="grid grid-cols-2 md:grid-cols-3 gap-4 md:gap-6">
          {ALL_TRADES.map((trade) => (
            <Link key={trade} href={`/services/${TRADE_TO_SLUG[trade]}`} className="h-full block">
              <div
                className={`glass glass-hover p-8 flex flex-col items-center justify-center text-center gap-3 cursor-pointer transition-all duration-300 hover:scale-[1.02] bg-gradient-to-br ${TRADE_HERO_GRADIENTS[trade]} h-full min-h-[200px]`}
              >
                <span className="text-5xl">{TRADE_ICONS[trade]}</span>
                <h2 className="text-lg md:text-xl font-bold text-white leading-tight">
                  {t(`trades.${TRADE_KEYS[trade]}`)}
                </h2>
                <p className="text-slate-400 text-sm">
                  {SUBCATEGORIES[trade].length} {t('services.nServices')}
                </p>
                <span className="text-slate-500 text-lg">→</span>
              </div>
            </Link>
          ))}
        </div>
      </div>
    </div>
  );
}
