'use client';

import { useLanguage } from '@/lib/i18n';
import { GlassCard } from '@/components/ui/GlassCard';

export default function TermsPage() {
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
          <h1 className="text-4xl md:text-5xl font-extrabold gradient-text mb-4">
            {t('terms.title')}
          </h1>
          <p className="text-slate-500 text-sm">
            {t('terms.lastUpdated')}
          </p>
        </section>

        <div className="space-y-6">
          {SECTIONS.map((section, idx) => (
            <GlassCard key={idx} className="p-6">
              <h2 className="text-lg font-semibold text-white mb-3">
                {`${idx + 1}. ${t(section.titleKey)}`}
              </h2>
              <p className="text-slate-300 text-sm leading-relaxed">
                {t(section.contentKey)}
              </p>
            </GlassCard>
          ))}
        </div>
      </div>
    </main>
  );
}
