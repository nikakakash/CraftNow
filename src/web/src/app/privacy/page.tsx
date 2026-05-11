import type { Metadata } from 'next';
import PrivacyPageClient from './PrivacyPageClient';

export const metadata: Metadata = {
  title: 'Privacy Policy',
  description:
    'How CraftNow collects, uses, and protects your personal data. Your privacy matters to us.',
};

export default function PrivacyPage() {
  return <PrivacyPageClient />;
}
