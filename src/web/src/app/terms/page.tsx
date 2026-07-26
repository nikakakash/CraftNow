import type { Metadata } from 'next';
import TermsPageClient from './TermsPageClient';

export const metadata: Metadata = {
  title: 'მომსახურების პირობები',
  description:
    'CraftNow-ის მომსახურების პირობები — ხელოსნების დაჯავშნის პლატფორმა საქართველოში.',
};

export default function TermsPage() {
  return <TermsPageClient />;
}
