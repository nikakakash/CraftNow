import type { Metadata } from 'next';
import { notFound } from 'next/navigation';
import { TRADE_SLUGS } from '@/lib/subcategories';
import ServiceTradeClient from './ServiceTradeClient';

/**
 * Server wrapper for a trade's service page (e.g. /services/plumber). Exists so
 * each trade gets its own Georgian <title>/description; the interactive UI
 * (subcategory picker + request form) lives in the client child, which reads the
 * slug via useParams. Invalid slugs are handled by the client's 404 view.
 */

// Georgian SEO copy per trade slug (primary market). Service/booking-focused,
// distinct from the craftsman-listing copy at /craftsmen/trade/[slug].
const TRADE_SEO: Record<string, { title: string; description: string }> = {
  plumber: {
    title: 'სანტექნიკის სერვისები თბილისში',
    description: 'გამოიძახე გადამოწმებული სანტექნიკოსი თბილისში — ონკანები, მილები, კანალიზაცია და სხვა. აირჩიე სერვისი და მიიღე შეთავაზება.',
  },
  electrician: {
    title: 'ელექტრიკის სერვისები თბილისში',
    description: 'გამოიძახე გადამოწმებული ელექტრიკოსი თბილისში — გაყვანილობა, განათება, ელექტროფარები და სხვა. აირჩიე სერვისი და მიიღე შეთავაზება.',
  },
  carpenter: {
    title: 'დურგლის სერვისები თბილისში',
    description: 'გამოიძახე გადამოწმებული დურგალი თბილისში — კარები, ავეჯი, პარკეტი და ხის სამუშაოები. აირჩიე სერვისი და მიიღე შეთავაზება.',
  },
  'drain-cleaning': {
    title: 'კანალიზაციის გაწმენდა თბილისში',
    description: 'გამოიძახე ოსტატი კანალიზაციისა და საკანალიზაციო მილების გასაწმენდად თბილისში. სწრაფი გამოძახება და გამჭვირვალე ფასები.',
  },
  handyman: {
    title: 'სახლის ხელოსნის სერვისები თბილისში',
    description: 'გამოიძახე ხელოსანი თბილისში სახლის წვრილმანი სამუშაოებისთვის — ავეჯის აწყობა, მონტაჟი, გადაზიდვა და სხვა.',
  },
  hvac: {
    title: 'გათბობა-გაგრილების სერვისები თბილისში',
    description: 'გამოიძახე ოსტატი კონდიციონერების, გამათბობლებისა და ქვაბების მონტაჟისა და შეკეთებისთვის თბილისში.',
  },
  finisher: {
    title: 'მოსაპირკეთებელი სერვისები თბილისში',
    description: 'გამოიძახე ოსტატი მოსაპირკეთებელი სამუშაოებისთვის თბილისში — კაფელი, შპალერი, შეღებვა, ლამინატი და სხვა.',
  },
};

export function generateStaticParams() {
  return Object.keys(TRADE_SLUGS).map((trade) => ({ trade }));
}

export async function generateMetadata({
  params,
}: {
  params: Promise<{ trade: string }>;
}): Promise<Metadata> {
  const { trade } = await params;
  const seo = TRADE_SEO[trade];
  if (!seo) return {};
  return {
    title: seo.title,
    description: seo.description,
    alternates: { canonical: `/services/${trade}` },
    openGraph: {
      title: `${seo.title} | CraftNow`,
      description: seo.description,
    },
  };
}

export default async function TradeServicesPage({
  params,
}: {
  params: Promise<{ trade: string }>;
}) {
  const { trade } = await params;
  if (!TRADE_SLUGS[trade]) notFound();
  return <ServiceTradeClient />;
}
