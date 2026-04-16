'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useLanguage } from '@/lib/i18n';

export function Footer() {
  const pathname = usePathname();
  const { t } = useLanguage();

  if (pathname.startsWith('/admin') || pathname.startsWith('/messages')) return null;

  return (
    <footer className="bg-[#0f0f0f] py-6 mt-auto">
      <div className="max-w-6xl mx-auto px-4 md:px-8 flex flex-col sm:flex-row items-center justify-between gap-3">
        <p className="text-stone-500 text-xs">
          &copy; 2026 CraftNow
        </p>
        <div className="flex items-center gap-4 text-stone-500 text-xs">
          <Link href="/about" className="hover:text-stone-300 transition-colors">{t('footer.aboutUs')}</Link>
          <Link href="/faq" className="hover:text-stone-300 transition-colors">{t('footer.faq')}</Link>
          <Link href="/contact" className="hover:text-stone-300 transition-colors">{t('footer.contact')}</Link>
          <Link href="/terms" className="hover:text-stone-300 transition-colors">{t('footer.termsLink')}</Link>
          <Link href="/privacy" className="hover:text-stone-300 transition-colors">{t('footer.privacyLink')}</Link>
        </div>
      </div>
    </footer>
  );
}
