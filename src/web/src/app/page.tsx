'use client';

import { useState, useEffect } from 'react';
import Link from 'next/link';
import { CraftsmanProfile, TradeType } from '@/lib/types';
import { TRADE_ICONS, TRADE_KEYS, ALL_TRADES } from '@/lib/constants';
import { SUBCATEGORIES, TRADE_TO_SLUG, TRADE_HERO_GRADIENTS } from '@/lib/subcategories';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';
import { Button } from '@/components/ui/Button';
import { CraftsmanCard } from '@/components/craftsmen/CraftsmanCard';

export default function Home() {
  const [craftsmen, setCraftsmen] = useState<CraftsmanProfile[]>([]);
  const [loading, setLoading] = useState(true);
  const { t } = useLanguage();

  const HERO_TRADES = ALL_TRADES.map(trade => ({
    trade,
    emoji: TRADE_ICONS[trade],
    labelKey: `trades.${TRADE_KEYS[trade]}`,
  }));

  const STEPS = [
    {
      num: '01',
      icon: '\u{1F50D}',
      titleKey: 'howItWorks.step1Title',
      descKey: 'howItWorks.step1Desc',
    },
    {
      num: '02',
      icon: '\u{1F4CB}',
      titleKey: 'howItWorks.step2Title',
      descKey: 'howItWorks.step2Desc',
    },
    {
      num: '03',
      icon: '\u2705',
      titleKey: 'howItWorks.step3Title',
      descKey: 'howItWorks.step3Desc',
    },
  ];

  useEffect(() => {
    api.craftsmen
      .list()
      .then((data) => setCraftsmen(data.items.slice(0, 6)))
      .catch(() => {})
      .finally(() => setLoading(false));
  }, []);

  return (
    <div>
      {/* ===== HERO ===== */}
      <section className="min-h-screen flex flex-col items-center justify-center text-center px-4 page-glow relative overflow-hidden">
        {/* Background decorations */}
        <div className="absolute top-1/4 left-1/4 w-96 h-96 bg-amber-500/10 rounded-full blur-3xl pointer-events-none" />
        <div className="absolute bottom-1/4 right-1/4 w-80 h-80 bg-red-500/5 rounded-full blur-3xl pointer-events-none" />

        <div className="relative z-10 max-w-4xl mx-auto">
          <h1 className="text-4xl md:text-6xl lg:text-7xl font-extrabold leading-tight animate-fade-in">
            {t('hero.title')}
            <br />
            <span className="gradient-text">{t('hero.titleHighlight')}</span>
          </h1>

          <p className="text-lg md:text-xl text-slate-400 mt-6 animate-fade-in stagger-1">
            {t('hero.subtitle')}
          </p>

          {/* Trade cards */}
          <div className="grid grid-cols-2 md:grid-cols-3 gap-4 mt-10 max-w-4xl mx-auto">
            {HERO_TRADES.map((item, i) => {
              return (
                <Link key={item.trade} href={`/services/${TRADE_TO_SLUG[item.trade]}`}>
                  <GlassCard
                    hover
                    className={`p-6 md:p-8 flex flex-col items-center gap-3 cursor-pointer animate-slide-up stagger-${Math.min(i % 3 + 1, 4)} bg-gradient-to-br ${TRADE_HERO_GRADIENTS[item.trade]}`}
                  >
                    <span className="text-5xl">{item.emoji}</span>
                    <span className="text-sm md:text-base font-semibold text-slate-200">
                      {t(item.labelKey)}
                    </span>
                    <span className="text-xs text-slate-500">
                      {SUBCATEGORIES[item.trade].length} {t('hero.nServices')}
                    </span>
                    <span className="text-slate-500">{'→'}</span>
                  </GlassCard>
                </Link>
              );
            })}
          </div>
        </div>

        {/* Scroll indicator */}
        <div className="absolute bottom-8 left-1/2 -translate-x-1/2 animate-bounce text-slate-500">
          <svg xmlns="http://www.w3.org/2000/svg" className="w-6 h-6" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
            <path strokeLinecap="round" strokeLinejoin="round" d="M19 9l-7 7-7-7" />
          </svg>
        </div>
      </section>

      {/* ===== HOW IT WORKS ===== */}
      <section className="py-20 md:py-28 px-4 max-w-6xl mx-auto">
        <div className="text-center mb-12">
          <h2 className="text-3xl font-bold">
            {t('howItWorks.title')}
          </h2>
          <div className="w-16 h-1 bg-gradient-to-r from-amber-500 to-red-500 rounded-full mx-auto mt-4" />
        </div>

        <div className="grid md:grid-cols-3 gap-6 mt-12">
          {STEPS.map((step, i) => (
            <GlassCard
              key={step.num}
              hover
              className={`p-8 text-center animate-slide-up stagger-${i + 1}`}
            >
              <span className="text-4xl font-extrabold gradient-text">{step.num}</span>
              <div className="text-3xl mt-3">{step.icon}</div>
              <h3 className="text-lg font-semibold text-white mt-4">{t(step.titleKey)}</h3>
              <p className="text-slate-400 mt-2">{t(step.descKey)}</p>
            </GlassCard>
          ))}
        </div>
      </section>

      {/* ===== FEATURED CRAFTSMEN ===== */}
      {(loading || craftsmen.length > 0) && (
        <section className="py-20 px-4 max-w-6xl mx-auto">
          <div className="text-center mb-12">
            <h2 className="text-3xl font-bold">
              {t('howItWorks.featuredCraftsmen')}
            </h2>
            <div className="w-16 h-1 bg-gradient-to-r from-amber-500 to-red-500 rounded-full mx-auto mt-4" />
          </div>

          {loading ? (
            <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6">
              {[1, 2, 3].map((i) => (
                <div
                  key={i}
                  className="glass rounded-2xl h-48 animate-pulse"
                />
              ))}
            </div>
          ) : (
            <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6">
              {craftsmen.map((c) => (
                <CraftsmanCard key={c.id} craftsman={c} />
              ))}
            </div>
          )}
        </section>
      )}

      {/* ===== CTA ===== */}
      <section className="py-20 px-4 max-w-4xl mx-auto">
        <GlassCard
          hover={false}
          className="text-center p-10 md:p-14 border-amber-500/20 shadow-[0_0_60px_rgba(245,158,11,0.08)]"
        >
          <h2 className="text-2xl md:text-3xl font-bold text-white mb-6">
            {t('cta.title')}
          </h2>
          <div className="flex flex-col sm:flex-row gap-4 justify-center">
            <Link href="/craftsmen">
              <Button size="lg">
                {t('cta.findCraftsman')}
              </Button>
            </Link>
            <Link href="/jobs/new">
              <Button variant="secondary" size="lg">
                {t('cta.postJob')}
              </Button>
            </Link>
          </div>
        </GlassCard>
      </section>
    </div>
  );
}
