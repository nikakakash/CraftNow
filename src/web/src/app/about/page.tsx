import type { Metadata } from 'next';
import AboutPageClient from './AboutPageClient';

export const metadata: Metadata = {
  title: 'About Us',
  description:
    'CraftNow connects customers with trusted craftsmen in Tbilisi. Learn about our mission, values, and how we make home services accessible.',
  openGraph: {
    title: 'About Us | CraftNow',
    description:
      'Learn about CraftNow — the platform connecting customers with trusted craftsmen in Tbilisi.',
  },
};

export default function AboutPage() {
  return <AboutPageClient />;
}
