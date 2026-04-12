'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useLanguage } from '@/lib/i18n';

export function Footer() {
  const pathname = usePathname();
  const { t } = useLanguage();

  // Hide footer on admin pages (admin has its own layout)
  if (pathname.startsWith('/admin') || pathname.startsWith('/messages')) return null;

  const NAV_LINKS = [
    { href: '/', label: t('nav.home') },
    { href: '/craftsmen', label: t('nav.craftsmen') },
    { href: '/jobs', label: t('nav.jobs') },
    { href: '/favorites', label: t('nav.favorites') },
    { href: '/settings', label: t('nav.settings') },
  ];

  const INFO_LINKS = [
    { href: '/about', label: t('footer.aboutUs') },
    { href: '/faq', label: t('footer.faq') },
    { href: '/contact', label: t('footer.contact') },
  ];

  return (
    <footer className="bg-navy-950 border-t border-white/5 py-12 mt-auto">
      <div className="max-w-6xl mx-auto px-4 md:px-8">
        <div className="grid grid-cols-1 md:grid-cols-4 gap-8">
          {/* Col 1: Brand */}
          <div>
            <span className="gradient-text font-extrabold text-xl">
              CraftNow
            </span>
            <p className="mt-2 text-slate-500 text-sm">
              {t('footer.tagline')}
            </p>
          </div>

          {/* Col 2: Navigation */}
          <div>
            <h3 className="text-slate-400 font-semibold text-sm mb-3">
              {t('footer.navigation')}
            </h3>
            <ul className="space-y-2">
              {NAV_LINKS.map((link) => (
                <li key={link.href}>
                  <Link
                    href={link.href}
                    className="text-slate-500 hover:text-slate-300 text-sm transition-colors"
                  >
                    {link.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          {/* Col 3: Information */}
          <div>
            <h3 className="text-slate-400 font-semibold text-sm mb-3">
              {t('footer.information')}
            </h3>
            <ul className="space-y-2">
              {INFO_LINKS.map((link) => (
                <li key={link.href}>
                  <Link
                    href={link.href}
                    className="text-slate-500 hover:text-slate-300 text-sm transition-colors"
                  >
                    {link.label}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          {/* Col 4: Contact */}
          <div>
            <h3 className="text-slate-400 font-semibold text-sm mb-3">
              {t('footer.contact')}
            </h3>
            <p className="text-slate-500 text-sm">{t('footer.location')}</p>
            <p className="text-slate-500 text-sm mt-1">+995 XXX XXX XXX</p>
          </div>
        </div>

        <div className="mt-10 pt-6 border-t border-white/5 flex flex-col sm:flex-row items-center justify-between gap-3">
          <p className="text-slate-500 text-xs">
            &copy; 2024 CraftNow. {t('footer.copyright')}
          </p>
          <div className="flex items-center gap-2 text-slate-500 text-xs">
            <Link href="/terms" className="hover:text-slate-300 transition-colors">
              {t('footer.termsLink')}
            </Link>
            <span>|</span>
            <Link href="/privacy" className="hover:text-slate-300 transition-colors">
              {t('footer.privacyLink')}
            </Link>
          </div>
        </div>
      </div>
    </footer>
  );
}
