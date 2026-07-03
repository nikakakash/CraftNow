import { cn } from '@/lib/utils';

/**
 * VISA + Mastercard "accepted payments" marks. Static SVGs from /public,
 * shown in the footer and on the pricing page (a Flitt go-live requirement).
 */
export function PaymentMarks({ className }: { className?: string }) {
  return (
    <div className={cn('flex items-center gap-2', className)}>
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img src="/visa.svg" alt="Visa" width={40} height={26} />
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img src="/mastercard.svg" alt="Mastercard" width={40} height={26} />
    </div>
  );
}
