import type { Metadata } from 'next';
import PrivacyPageClient from './PrivacyPageClient';

export const metadata: Metadata = {
  title: 'კონფიდენციალურობის პოლიტიკა',
  description:
    'როგორ აგროვებს, იყენებს და იცავს CraftNow თქვენს პერსონალურ მონაცემებს. თქვენი კონფიდენციალურობა ჩვენთვის მნიშვნელოვანია.',
};

export default function PrivacyPage() {
  return <PrivacyPageClient />;
}
