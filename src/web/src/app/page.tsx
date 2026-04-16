'use client';

import { useState, useEffect } from 'react';
import Link from 'next/link';
import { useRouter } from 'next/navigation';
import { CraftsmanProfile, TradeType } from '@/lib/types';
import { TRADE_KEYS, ALL_TRADES, TRADE_ICON_COLORS } from '@/lib/constants';
import { SUBCATEGORIES, TRADE_TO_SLUG } from '@/lib/subcategories';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { Button } from '@/components/ui/Button';
import { TradeIcon } from '@/components/ui/TradeIcon';
import { CraftsmanCard } from '@/components/craftsmen/CraftsmanCard';
import { Search } from 'lucide-react';

export default function Home() {
  const [craftsmen, setCraftsmen] = useState<CraftsmanProfile[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchQuery, setSearchQuery] = useState('');
  const { t } = useLanguage();
  const router = useRouter();

  useEffect(() => {
    api.craftsmen
      .list()
      .then((data) => setCraftsmen(data.items.slice(0, 6)))
      .catch(() => {})
      .finally(() => setLoading(false));
  }, []);

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
    if (searchQuery.trim()) {
      router.push(`/craftsmen?search=${encodeURIComponent(searchQuery.trim())}`);
    }
  };

  return (
    <div>
      {/* ===== HERO ===== */}
      <section className="pt-12 pb-16 md:pt-20 md:pb-24 px-4 text-center bg-gradient-to-b from-[#FFFDF7] to-[#FFF9ED] dark:from-stone-950 dark:to-stone-900/50">
        <div className="max-w-2xl mx-auto animate-fade-in">
          <div className="text-[11px] uppercase tracking-[2px] text-amber-600 dark:text-amber-400 font-semibold mb-3">
            {t('hero.badge') || "Tbilisi's trusted craftsmen"}
          </div>
          <h1 className="text-3xl md:text-5xl font-extrabold text-stone-900 dark:text-stone-100 leading-tight">
            {t('hero.title')}
          </h1>
          <p className="text-base md:text-lg text-stone-500 dark:text-stone-400 mt-4 max-w-md mx-auto leading-relaxed">
            {t('hero.subtitle')}
          </p>

          {/* Search bar */}
          <form onSubmit={handleSearch} className="max-w-lg mx-auto mt-8 flex gap-2">
            <div className="flex-1 relative">
              <Search className="absolute left-3.5 top-1/2 -translate-y-1/2 w-4 h-4 text-stone-400 dark:text-stone-500" />
              <input
                type="text"
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                placeholder={t('hero.searchPlaceholder') || 'What do you need help with?'}
                className="w-full bg-white dark:bg-stone-800 border-[1.5px] border-stone-300 dark:border-stone-700 rounded-[10px] pl-10 pr-4 py-2.5 text-stone-900 dark:text-stone-100 placeholder:text-stone-400 dark:placeholder:text-stone-500 focus:outline-none focus:ring-[3px] focus:ring-amber-500/15 focus:border-amber-500 transition-all duration-200"
              />
            </div>
            <Button type="submit" size="md">{t('hero.search') || 'Search'}</Button>
          </form>

          {/* Trust signals */}
          <div className="flex flex-wrap justify-center gap-x-6 gap-y-1 mt-5 text-xs text-stone-500 dark:text-stone-400">
            <span>✓ {t('hero.trustVerified') || '120+ verified pros'}</span>
            <span>✓ {t('hero.trustFree') || 'Free quotes'}</span>
            <span>✓ {t('hero.trustRated') || 'Rated by real customers'}</span>
          </div>
        </div>
      </section>

      {/* ===== TRADE CATEGORIES ===== */}
      <section className="py-14 md:py-20 px-4 max-w-3xl mx-auto">
        <div className="text-center mb-8">
          <h2 className="text-xl md:text-2xl font-bold text-stone-900 dark:text-stone-100">{t('hero.popularServices') || 'Popular services'}</h2>
          <p className="text-sm text-stone-500 dark:text-stone-400 mt-1">{t('hero.chooseCategory') || 'Choose a category to get started'}</p>
        </div>

        <div className="grid grid-cols-2 md:grid-cols-3 gap-3">
          {ALL_TRADES.map((trade) => (
            <Link key={trade} href={`/services/${TRADE_TO_SLUG[trade]}`}>
              <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[12px] p-4 text-center transition-all duration-200 hover:shadow-md dark:hover:shadow-none hover:-translate-y-[1px] cursor-pointer">
                <TradeIcon trade={trade} size="md" />
                <div className="text-sm font-semibold text-stone-900 dark:text-stone-100 mt-2">
                  {t(`trades.${TRADE_KEYS[trade]}`)}
                </div>
                <div className="text-xs text-stone-400 dark:text-stone-500 mt-0.5">
                  {SUBCATEGORIES[trade].length} {t('hero.nServices')}
                </div>
              </div>
            </Link>
          ))}
        </div>
      </section>

      {/* ===== HOW IT WORKS ===== */}
      <section className="py-14 md:py-20 px-4 bg-[#FFF9ED] dark:bg-stone-900/50">
        <div className="max-w-3xl mx-auto">
          <div className="text-center mb-10">
            <h2 className="text-xl md:text-2xl font-bold text-stone-900 dark:text-stone-100">
              {t('howItWorks.title')}
            </h2>
          </div>

          <div className="grid md:grid-cols-3 gap-8">
            {[
              { num: 1, titleKey: 'howItWorks.step1Title', descKey: 'howItWorks.step1Desc' },
              { num: 2, titleKey: 'howItWorks.step2Title', descKey: 'howItWorks.step2Desc' },
              { num: 3, titleKey: 'howItWorks.step3Title', descKey: 'howItWorks.step3Desc' },
            ].map((step) => (
              <div key={step.num} className="text-center">
                <div className="w-11 h-11 bg-stone-900 text-white rounded-full flex items-center justify-center mx-auto mb-3 text-base font-bold">
                  {step.num}
                </div>
                <h3 className="text-sm font-semibold text-stone-900 dark:text-stone-100 mb-1">{t(step.titleKey)}</h3>
                <p className="text-xs text-stone-500 dark:text-stone-400 leading-relaxed">{t(step.descKey)}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* ===== FEATURED CRAFTSMEN ===== */}
      {(loading || craftsmen.length > 0) && (
        <section className="py-14 md:py-20 px-4 max-w-6xl mx-auto">
          <div className="flex items-center justify-between mb-6">
            <h2 className="text-xl md:text-2xl font-bold text-stone-900 dark:text-stone-100">
              {t('howItWorks.featuredCraftsmen')}
            </h2>
            <Link href="/craftsmen" className="text-sm text-amber-600 dark:text-amber-400 font-semibold hover:text-amber-700">
              {t('hero.viewAll') || 'View all'} →
            </Link>
          </div>

          {loading ? (
            <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-4">
              {[1, 2, 3].map((i) => (
                <div
                  key={i}
                  className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] h-48 animate-pulse"
                />
              ))}
            </div>
          ) : (
            <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-4">
              {craftsmen.map((c) => (
                <CraftsmanCard key={c.id} craftsman={c} />
              ))}
            </div>
          )}
        </section>
      )}

      {/* ===== CTA ===== */}
      <section className="py-14 md:py-20 px-4">
        <div className="max-w-3xl mx-auto bg-stone-900 rounded-2xl text-center p-10 md:p-14">
          <h2 className="text-xl md:text-2xl font-bold text-white mb-2">
            {t('cta.craftsmanTitle') || t('cta.title')}
          </h2>
          <p className="text-stone-400 text-sm mb-6">
            {t('cta.craftsmanSubtitle') || 'Join CraftNow and start getting clients today'}
          </p>
          <Link href="/auth/register">
            <Button variant="accent" size="lg">
              {t('cta.registerCraftsman') || t('cta.findCraftsman')}
            </Button>
          </Link>
        </div>
      </section>
    </div>
  );
}
