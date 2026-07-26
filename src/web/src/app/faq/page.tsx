import type { Metadata } from 'next';
import FaqPageClient from './FaqPageClient';

export const metadata: Metadata = {
  title: 'ხშირად დასმული კითხვები',
  description:
    'ხშირად დასმული კითხვები CraftNow-ის შესახებ — როგორ დაჯავშნო ხელოსანი, განათავსო სამუშაო, დატოვო შეფასება და სხვა.',
  openGraph: {
    title: 'ხშირად დასმული კითხვები | CraftNow',
    description:
      'პასუხები CraftNow-ზე ხელოსნების დაჯავშნის ხშირ კითხვებზე.',
  },
};

export default function FaqPage() {
  return <FaqPageClient />;
}
