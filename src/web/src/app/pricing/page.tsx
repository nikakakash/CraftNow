import type { Metadata } from 'next';
import PricingPageClient from './PricingPageClient';

export const metadata: Metadata = {
  title: 'ფასები',
  description:
    'CraftNow-ის კოინ-პაკეტები და ფასები ლარში. ხელოსნები ყიდულობენ კოინებს სამუშაოების მისაღებად და კლიენტის კონტაქტების სანახავად.',
  openGraph: {
    title: 'ფასები | CraftNow',
    description: 'კოინ-პაკეტები და ფასები ლარში.',
  },
};

export default function PricingPage() {
  return <PricingPageClient />;
}
