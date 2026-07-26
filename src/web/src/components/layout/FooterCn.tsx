'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useLanguage } from '@/lib/i18n';
import { ALL_TRADES, TRADE_KEYS } from '@/lib/constants';
import { TRADE_TO_SLUG } from '@/lib/subcategories';
import { PaymentMarks } from '@/components/editorial/PaymentMarks';

/**
 * Editorial footer. Four-column layout (logo + tagline / services / info /
 * legal) above a hairline-separated bottom meta row with copyright and the
 * Tbilisi coordinates. Replaces the old single-row footer; functionally
 * identical set of links, much richer layout.
 *
 * Pathname guards mirror the old Footer: hidden on /admin (has own chrome)
 * and /messages (chat pane reserves the full viewport).
 */
export function FooterCn() {
  const pathname = usePathname();
  const { t } = useLanguage();

  if (pathname.startsWith('/admin') || pathname.startsWith('/messages')) return null;

  // All seven trades — the footer must mirror the full catalog, not a subset
  // (audit finding #23 flagged the two missing categories). Driven off
  // ALL_TRADES so a new trade appears here automatically.
  const servicesColumn = ALL_TRADES;

  return (
    <footer
      className="mt-auto"
      style={{
        borderTop: '1px solid var(--line-soft)',
        padding: '60px 0 40px',
        color: 'var(--ink)',
      }}
    >
      <div className="container">
        <div className="grid grid-cols-2 md:grid-cols-[2fr_1fr_1fr_1fr] gap-10">
          {/* Logo + tagline */}
          <div className="col-span-2 md:col-span-1">
            <div className="flex items-baseline mb-4" role="img" aria-label="CraftNow">
              <span className="serif italic" style={{ fontSize: 32 }}>Craft</span>
              <span className="font-semibold" style={{ fontSize: 16 }}>Now</span>
              <span
                className="inline-block rounded-full ml-0.5"
                style={{ width: 6, height: 6, background: 'var(--accent)' }}
              />
            </div>
            <p className="text-[13px] leading-[1.55] opacity-55 max-w-[320px] m-0">
              {t('footer.tagline')}
            </p>
          </div>

          {/* Services — static trade list */}
          <div>
            <div className="font-mono text-[11px] uppercase tracking-[0.08em] opacity-55 mb-4">
              {t('nav.services')}
            </div>
            {servicesColumn.map((trade) => (
              <Link
                key={trade}
                href={`/craftsmen/trade/${TRADE_TO_SLUG[trade]}`}
                className="marker-link text-[13px] mb-2"
                // Inline `display: block` beats `.marker-link { display: inline-block }`
                // in globals.css. Without it, every column's links collapse onto
                // one line with no separator (e.g. "ჩვენს შესახებFAQკონტაქტი").
                style={{ color: 'var(--ink)', opacity: 0.85, display: 'block' }}
              >
                {t(`trades.${TRADE_KEYS[trade]}`)}
              </Link>
            ))}
          </div>

          {/* Information */}
          <div>
            <div className="font-mono text-[11px] uppercase tracking-[0.08em] opacity-55 mb-4">
              {t('footer.information')}
            </div>
            {[
              { href: '/about', label: t('footer.aboutUs') },
              { href: '/pricing', label: t('pricing.kicker') },
              { href: '/faq', label: t('footer.faq') },
              { href: '/contact', label: t('footer.contact') },
            ].map((l) => (
              <Link
                key={l.href}
                href={l.href}
                className="marker-link text-[13px] mb-2"
                // Inline `display: block` beats `.marker-link { display: inline-block }`
                // in globals.css. Without it, every column's links collapse onto
                // one line with no separator (e.g. "ჩვენს შესახებFAQკონტაქტი").
                style={{ color: 'var(--ink)', opacity: 0.85, display: 'block' }}
              >
                {l.label}
              </Link>
            ))}
          </div>

          {/* Legal */}
          <div>
            <div className="font-mono text-[11px] uppercase tracking-[0.08em] opacity-55 mb-4">
              {t('footer.legal')}
            </div>
            {[
              { href: '/terms', label: t('footer.termsLink') },
              { href: '/privacy', label: t('footer.privacyLink') },
            ].map((l) => (
              <Link
                key={l.href}
                href={l.href}
                className="marker-link text-[13px] mb-2"
                // Inline `display: block` beats `.marker-link { display: inline-block }`
                // in globals.css. Without it, every column's links collapse onto
                // one line with no separator (e.g. "ჩვენს შესახებFAQკონტაქტი").
                style={{ color: 'var(--ink)', opacity: 0.85, display: 'block' }}
              >
                {l.label}
              </Link>
            ))}
          </div>
        </div>

        {/* Accepted payments */}
        <div
          className="mt-[52px] pt-7 flex items-center gap-3 flex-wrap"
          style={{ borderTop: '1px solid var(--line-soft)' }}
        >
          <span className="font-mono text-[11px] uppercase tracking-[0.08em] opacity-55">
            {t('pricing.accepted')}
          </span>
          <PaymentMarks />
        </div>

        {/* Bottom meta — mono, half-opacity */}
        <div className="mt-7 flex justify-between flex-wrap gap-3 font-mono text-[11px] opacity-50">
          <span>© 2026 CRAFTNOW · {t('footer.location').toUpperCase()}</span>
          <span>MADE IN TBILISI — 41.7°N, 44.8°E</span>
        </div>
      </div>
    </footer>
  );
}
