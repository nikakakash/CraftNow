'use client';

import { GlassCard } from './GlassCard';

interface AddressMapProps {
  address: string;
}

export function AddressMap({ address }: AddressMapProps) {
  if (!address) return null;

  const url = `https://maps.google.com/maps?q=${encodeURIComponent(address + ', Tbilisi, Georgia')}&output=embed`;

  return (
    <GlassCard className="overflow-hidden p-0">
      <iframe
        src={url}
        width="100%"
        height="200"
        style={{ border: 0, borderRadius: '0.75rem' }}
        loading="lazy"
        allowFullScreen={false}
        referrerPolicy="no-referrer-when-downgrade"
      />
    </GlassCard>
  );
}
