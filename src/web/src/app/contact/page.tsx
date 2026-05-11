import type { Metadata } from 'next';
import ContactPageClient from './ContactPageClient';

export const metadata: Metadata = {
  title: 'Contact',
  description:
    'Get in touch with the CraftNow team. We are based in Tbilisi, Georgia and happy to help with any questions.',
  openGraph: {
    title: 'Contact | CraftNow',
    description: 'Reach the CraftNow team in Tbilisi, Georgia.',
  },
};

export default function ContactPage() {
  return <ContactPageClient />;
}
