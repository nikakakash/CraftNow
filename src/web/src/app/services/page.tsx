import type { Metadata } from 'next';
import ServicesPageClient from './ServicesPageClient';

export const metadata: Metadata = {
  title: 'Home Services',
  description:
    'Request plumbing, electrical, carpentry, drain cleaning, HVAC, finishing and handyman services in Tbilisi. Get quotes from verified craftsmen.',
  openGraph: {
    title: 'Home Services | CraftNow',
    description:
      'Request home services in Tbilisi. Get quotes from verified craftsmen.',
  },
};

export default function ServicesPage() {
  return <ServicesPageClient />;
}
