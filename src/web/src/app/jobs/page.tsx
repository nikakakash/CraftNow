import type { Metadata } from 'next';
import JobsPageClient from './JobsPageClient';

export const metadata: Metadata = {
  title: 'ღია სამუშაოები თბილისში',
  description:
    'თბილისელი კლიენტების ღია განცხადებები ხელოსნებისთვის. მიიღე სანტექნიკის, ელექტრობის, დურგლობისა და სახლის მოვლის სამუშაოები.',
  openGraph: {
    title: 'ღია სამუშაოები თბილისში | CraftNow',
    description:
      'თბილისელი კლიენტების ღია განცხადებები — იპოვე და მიიღე სამუშაო.',
  },
};

export default function JobsPage() {
  return <JobsPageClient />;
}
