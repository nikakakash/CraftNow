'use client';

import Link from 'next/link';
import { useLanguage } from '@/lib/i18n';

export default function AboutPageClient() {
  const { t } = useLanguage();

  const DIFFERENCES = [
    { icon: '\u2B50', titleKey: 'about.diffTrustTitle', descKey: 'about.diffTrustDesc' },
    { icon: '\u{1F3AF}', titleKey: 'about.diffSimpleTitle', descKey: 'about.diffSimpleDesc' },
    { icon: '\u{1F6E1}\uFE0F', titleKey: 'about.diffSafeTitle', descKey: 'about.diffSafeDesc' },
  ];

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-5xl mx-auto">
        <section className="text-center mb-16">
          <h1 className="text-4xl md:text-5xl text-stone-900 dark:text-stone-100 font-extrabold mb-4">
            {t('about.title')}
          </h1>
          <p className="text-stone-500 dark:text-stone-400 text-lg max-w-2xl mx-auto">
            {t('about.subtitle')}
          </p>
        </section>

        <section className="mb-16">
          <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-8">
            <h2 className="text-2xl font-bold text-stone-900 dark:text-stone-100 mb-6">
              {t('about.missionTitle')}
            </h2>
            <div className="space-y-4 text-stone-700 dark:text-stone-300 leading-relaxed">
              <p>{t('about.missionP1')}</p>
              <p>{t('about.missionP2')}</p>
              <p>{t('about.missionP3')}</p>
            </div>
          </div>
        </section>

        <section className="mb-16">
          <h2 className="text-2xl font-bold text-stone-900 dark:text-stone-100 text-center mb-8">
            {t('about.differenceTitle')}
          </h2>
          <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
            {DIFFERENCES.map((item) => (
              <div key={item.titleKey} className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6 text-center">
                <div className="text-4xl mb-4">{item.icon}</div>
                <h3 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-2">
                  {t(item.titleKey)}
                </h3>
                <p className="text-stone-500 dark:text-stone-400 text-sm">{t(item.descKey)}</p>
              </div>
            ))}
          </div>
        </section>

        <section className="mb-16">
          <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-8">
            <h2 className="text-2xl font-bold text-stone-900 dark:text-stone-100 mb-6">
              {t('about.storyTitle')}
            </h2>
            <div className="space-y-4 text-stone-700 dark:text-stone-300 leading-relaxed">
              <p>{t('about.storyP1')}</p>
              <p>{t('about.storyP2')}</p>
            </div>
          </div>
        </section>

        <section className="text-center">
          <div className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-10">
            <h2 className="text-2xl font-bold text-stone-900 dark:text-stone-100 mb-4">
              {t('about.ctaTitle')}
            </h2>
            <p className="text-stone-500 dark:text-stone-400 mb-8 max-w-lg mx-auto">
              {t('about.ctaSubtitle')}
            </p>
            <div className="flex flex-col sm:flex-row gap-4 justify-center">
              <Link
                href="/auth/register?role=customer"
                className="px-7 py-3.5 bg-gradient-to-r from-amber-500 to-amber-600 text-white font-bold rounded-xl hover:shadow-lg hover:shadow-amber-500/25 hover:scale-[1.02] transition-all duration-300"
              >
                {t('about.registerAsCustomer')}
              </Link>
              <Link
                href="/auth/register?role=craftsman"
                className="px-7 py-3.5 bg-white dark:bg-stone-800 border border-[#e8e2d6] dark:border-stone-700 text-stone-700 dark:text-stone-300 hover:border-amber-500/30 rounded-xl font-medium transition-all duration-300"
              >
                {t('about.registerAsCraftsman')}
              </Link>
            </div>
          </div>
        </section>
      </div>
    </main>
  );
}
