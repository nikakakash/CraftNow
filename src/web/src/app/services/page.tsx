import type { Metadata } from 'next';
import ServicesPageClient from './ServicesPageClient';

export const metadata: Metadata = {
  title: 'სერვისები და ხელობები',
  description:
    'სანტექნიკა, ელექტრობა, დურგლობა, საკანალიზაციო სამუშაოები, გათბობა-გაგრილება, მოსაპირკეთებელი და სახლის მოვლის სერვისები თბილისში. მიიღე შეთავაზებები გადამოწმებული ოსტატებისგან.',
  openGraph: {
    title: 'სერვისები და ხელობები | CraftNow',
    description:
      'იპოვე სახლის სერვისები თბილისში და მიიღე შეთავაზებები გადამოწმებული ოსტატებისგან.',
  },
};

export default function ServicesPage() {
  return <ServicesPageClient />;
}
