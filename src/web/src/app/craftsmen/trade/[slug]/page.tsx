import type { Metadata } from 'next';
import { notFound } from 'next/navigation';
import CraftsmenPageClient from '../../CraftsmenPageClient';
import { TRADE_SLUGS } from '@/lib/subcategories';

/**
 * Readable, crawlable per-trade craftsman landing pages, e.g.
 * /craftsmen/trade/electrician. Each has its own Georgian title, <h1>,
 * description and canonical URL — unlike the /craftsmen?trade=N query pages,
 * which are indistinguishable to crawlers (audit finding #12).
 *
 * A dedicated /trade/ subtree is used (rather than /craftsmen/[slug]) because
 * /craftsmen/[id] already exists for craftsman profiles, and two differently
 * named dynamic segments cannot coexist at the same routing level.
 */

// Georgian SEO copy per trade slug (primary market language). The root layout's
// title template appends " | CraftNow".
const TRADE_SEO: Record<string, { title: string; description: string }> = {
  plumber: {
    title: 'სანტექნიკოსები თბილისში',
    description:
      'იპოვე გადამოწმებული სანტექნიკოსი თბილისში — ონკანები, მილები, კანალიზაცია და სხვა. შეადარე ფასები, წაიკითხე შეფასებები და დაჯავშნე პირდაპირ.',
  },
  electrician: {
    title: 'ელექტრიკოსები თბილისში',
    description:
      'იპოვე გადამოწმებული ელექტრიკოსი თბილისში — გაყვანილობა, განათება, ელექტროფარები და სხვა. შეადარე ფასები და დაჯავშნე პირდაპირ.',
  },
  carpenter: {
    title: 'დურგლები თბილისში',
    description:
      'იპოვე გადამოწმებული დურგალი თბილისში — კარები, ავეჯი, პარკეტი და ხის სამუშაოები. შეადარე ფასები და დაჯავშნე პირდაპირ.',
  },
  'drain-cleaning': {
    title: 'კანალიზაციის გაწმენდა თბილისში',
    description:
      'იპოვე გადამოწმებული ოსტატი კანალიზაციისა და საკანალიზაციო მილების გასაწმენდად თბილისში. სწრაფი გამოძახება და გამჭვირვალე ფასები.',
  },
  handyman: {
    title: 'უნივერსალური ხელოსნები თბილისში',
    description:
      'იპოვე ხელოსანი თბილისში სახლის ნებისმიერი წვრილმანი სამუშაოსთვის — ავეჯის აწყობა, მონტაჟი, გადაზიდვა და სხვა.',
  },
  hvac: {
    title: 'გათბობა-გაგრილება თბილისში',
    description:
      'იპოვე გადამოწმებული ოსტატი კონდიციონერების, გამათბობლებისა და ქვაბების მონტაჟისა და შეკეთებისთვის თბილისში.',
  },
  finisher: {
    title: 'მოსაპირკეთებელი სამუშაოები თბილისში',
    description:
      'იპოვე გადამოწმებული ოსტატი მოსაპირკეთებელი სამუშაოებისთვის თბილისში — კაფელი, შპალერი, შეღებვა, ლამინატი და სხვა.',
  },
};

export function generateStaticParams() {
  return Object.keys(TRADE_SLUGS).map((slug) => ({ slug }));
}

export async function generateMetadata({
  params,
}: {
  params: Promise<{ slug: string }>;
}): Promise<Metadata> {
  const { slug } = await params;
  const seo = TRADE_SEO[slug];
  if (!seo) return {};
  return {
    title: seo.title,
    description: seo.description,
    alternates: { canonical: `/craftsmen/trade/${slug}` },
    openGraph: {
      title: `${seo.title} | CraftNow`,
      description: seo.description,
    },
  };
}

export default async function CraftsmenTradePage({
  params,
}: {
  params: Promise<{ slug: string }>;
}) {
  const { slug } = await params;
  const trade = TRADE_SLUGS[slug];
  if (!trade) notFound();
  return <CraftsmenPageClient trade={trade} />;
}
