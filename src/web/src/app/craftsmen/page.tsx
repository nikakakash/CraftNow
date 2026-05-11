import type { Metadata } from 'next';
import CraftsmenPageClient from './CraftsmenPageClient';

export const metadata: Metadata = {
  title: 'Find Craftsmen in Tbilisi',
  description:
    'Browse verified plumbers, electricians, carpenters and more in Tbilisi. Read reviews, compare prices, and book directly.',
  openGraph: {
    title: 'Find Craftsmen in Tbilisi | CraftNow',
    description:
      'Browse verified plumbers, electricians, carpenters and more in Tbilisi.',
  },
};

export default function CraftsmenPage() {
  return <CraftsmenPageClient />;
}
