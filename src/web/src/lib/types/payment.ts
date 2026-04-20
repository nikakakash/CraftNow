import type { PaymentStatus } from './enums';

export interface PaymentDto {
  id: string;
  bookingId: string;
  amount: number;
  currency: string;
  provider: string;
  externalId?: string | null;
  checkoutUrl?: string | null;
  status: PaymentStatus;
  statusText?: string;
  errorMessage?: string | null;
  createdAt: string;
  paidAt?: string | null;
  refundedAt?: string | null;
}

export interface CreatePaymentRequest {
  bookingId: string;
  amount: number;
  currency?: string;
}

export interface RefundRequestDto {
  paymentId: string;
  amount: number;
  reason: string;
}
