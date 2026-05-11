import type { Metadata } from 'next';
import FaqPageClient from './FaqPageClient';

export const metadata: Metadata = {
  title: 'FAQ',
  description:
    'Frequently asked questions about CraftNow — how to book craftsmen, post jobs, leave reviews, and more.',
  openGraph: {
    title: 'FAQ | CraftNow',
    description:
      'Answers to common questions about booking craftsmen on CraftNow.',
  },
};

export default function FaqPage() {
  return <FaqPageClient />;
}
