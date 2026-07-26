import type { Metadata } from 'next';
import type { ReactNode } from 'react';

// Account-only / transactional area — keep it out of search indexes while still
// allowing crawlers to follow links out of it (audit finding #13).
export const metadata: Metadata = {
  robots: { index: false, follow: true },
};

export default function NoIndexLayout({ children }: { children: ReactNode }) {
  return children;
}
