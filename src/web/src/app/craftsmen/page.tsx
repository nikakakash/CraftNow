import type { Metadata } from 'next';
import CraftsmenPageClient from './CraftsmenPageClient';

export const metadata: Metadata = {
  title: 'ხელოსნები თბილისში',
  description:
    'დაათვალიერე თბილისის გადამოწმებული სანტექნიკოსები, ელექტრიკოსები, დურგლები და სხვა ოსტატები. წაიკითხე შეფასებები, შეადარე ფასები და დაჯავშნე პირდაპირ.',
  openGraph: {
    title: 'ხელოსნები თბილისში | CraftNow',
    description:
      'დაათვალიერე თბილისის გადამოწმებული ხელოსნები — სანტექნიკოსები, ელექტრიკოსები, დურგლები და სხვა.',
  },
};

export default function CraftsmenPage() {
  return <CraftsmenPageClient />;
}
