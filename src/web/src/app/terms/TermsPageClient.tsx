'use client';

import { useLanguage } from '@/lib/i18n';

export default function TermsPageClient() {
  const { t } = useLanguage();

  const SECTIONS = [
    { titleKey: 'terms.section1Title', contentKey: 'terms.section1Content' },
    { titleKey: 'terms.section2Title', contentKey: 'terms.section2Content' },
    { titleKey: 'terms.section3Title', contentKey: 'terms.section3Content' },
    { titleKey: 'terms.section4Title', contentKey: 'terms.section4Content' },
    { titleKey: 'terms.section5Title', contentKey: 'terms.section5Content' },
    { titleKey: 'terms.section6Title', contentKey: 'terms.section6Content' },
  ];

  return (
    <main className="min-h-screen pt-24 pb-16 px-4 md:px-8">
      <div className="max-w-4xl mx-auto">
        <section className="text-center mb-12">
          <h1 className="text-4xl md:text-5xl text-stone-900 dark:text-stone-100 font-extrabold mb-4">
            {t('terms.title')}
          </h1>
          <p className="text-stone-400 dark:text-stone-500 text-sm">
            {t('terms.lastUpdated')}
          </p>
        </section>

        <div className="space-y-6">
          {SECTIONS.map((section, idx) => (
            <div key={idx} className="bg-white dark:bg-stone-800/80 border border-[#e8e2d6] dark:border-stone-800 rounded-[14px] shadow-[0_1px_3px_rgba(0,0,0,0.04)] dark:shadow-none p-6">
              <h2 className="text-lg font-semibold text-stone-900 dark:text-stone-100 mb-3">
                {`${idx + 1}. ${t(section.titleKey)}`}
              </h2>
              <p className="text-stone-700 dark:text-stone-300 text-sm leading-relaxed">
                {t(section.contentKey)}
              </p>
            </div>
          ))}
        </div>
      </div>
    </main>
  );
}
