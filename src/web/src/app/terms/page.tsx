import type { Metadata } from 'next';
import TermsPageClient from './TermsPageClient';

export const metadata: Metadata = {
  title: 'Terms of Service',
  description:
    'Terms of Service for CraftNow — the craftsman booking platform in Georgia.',
};

export default function TermsPage() {
  return <TermsPageClient />;
}
