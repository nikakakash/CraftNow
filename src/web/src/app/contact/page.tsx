import type { Metadata } from 'next';
import ContactPageClient from './ContactPageClient';

export const metadata: Metadata = {
  title: 'კონტაქტი',
  description:
    'დაუკავშირდი CraftNow-ის გუნდს. ჩვენ თბილისში ვართ და მოხარული ვიქნებით დაგეხმაროთ ნებისმიერ კითხვაში.',
  openGraph: {
    title: 'კონტაქტი | CraftNow',
    description: 'დაუკავშირდი CraftNow-ის გუნდს თბილისში, საქართველო.',
  },
};

export default function ContactPage() {
  return <ContactPageClient />;
}
