import type { Metadata } from 'next';
import PricingPageClient from './PricingPageClient';

export const metadata: Metadata = {
  title: 'Pricing',
  description:
    'CraftNow coin packages and prices in GEL. Craftsmen buy coins to accept jobs and reveal client contacts.',
  openGraph: {
    title: 'Pricing | CraftNow',
    description: 'Coin packages and prices in GEL.',
  },
};

export default function PricingPage() {
  return <PricingPageClient />;
}
