import type { Metadata } from 'next';
import JobsPageClient from './JobsPageClient';

export const metadata: Metadata = {
  title: 'Browse Jobs',
  description:
    'Open job requests from customers in Tbilisi. Bid on plumbing, electrical, carpentry and handyman jobs.',
  openGraph: {
    title: 'Browse Jobs | CraftNow',
    description:
      'Open job requests from customers in Tbilisi. Bid and win work.',
  },
};

export default function JobsPage() {
  return <JobsPageClient />;
}
