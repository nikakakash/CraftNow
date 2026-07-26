import type { Metadata } from 'next';
import AboutPageClient from './AboutPageClient';

export const metadata: Metadata = {
  title: 'ჩვენ შესახებ',
  description:
    'CraftNow აკავშირებს მომხმარებლებს თბილისის სანდო ხელოსნებთან. გაიგე ჩვენი მისია, ღირებულებები და როგორ ვხდით სახლის სერვისებს ხელმისაწვდომს.',
  openGraph: {
    title: 'ჩვენ შესახებ | CraftNow',
    description:
      'გაიცანი CraftNow — პლატფორმა, რომელიც მომხმარებლებს თბილისის სანდო ხელოსნებთან აკავშირებს.',
  },
};

export default function AboutPage() {
  return <AboutPageClient />;
}
