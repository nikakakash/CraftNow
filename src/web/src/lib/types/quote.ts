import type { QuoteStatus } from './enums';

export interface QuoteLineItemDto {
  id: string;
  description: string;
  unitPrice: number;
  quantity: number;
  total: number;
}

export interface QuoteDto {
  id: string;
  bookingId?: string | null;
  craftsmanId: string;
  craftsmanName: string;
  title: string;
  notes?: string | null;
  currency: string;
  total: number;
  status: QuoteStatus;
  statusText?: string;
  createdAt: string;
  sentAt?: string | null;
  acceptedAt?: string | null;
  expiresAt?: string | null;
  lineItems: QuoteLineItemDto[];
}

export interface CreateQuoteLineItem {
  description: string;
  unitPrice: number;
  quantity: number;
}

export interface CreateQuoteRequest {
  bookingId?: string | null;
  title: string;
  notes?: string;
  currency?: string;
  expiresAt?: string | null;
  lineItems: CreateQuoteLineItem[];
}
