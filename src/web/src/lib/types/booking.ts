import type { BookingStatus, TradeType } from './enums';

export interface BookingDto {
  id: string;
  customerId: string;
  customerName: string;
  customerPhone: string;
  customerWhatsApp: string;
  craftsmanId: string;
  craftsmanName: string;
  craftsmanPhone: string;
  craftsmanWhatsApp: string;
  tradeType: TradeType;
  description: string;
  preferredDate: string;
  status: BookingStatus;
  createdAt: string;
  address?: string;
  contactPhone?: string;
  imageUrls: string[];
}

export interface CreateBookingRequest {
  craftsmanId: string;
  tradeType: TradeType;
  description: string;
  preferredDate: string;
  address?: string;
  contactPhone?: string;
  imageUrls?: string[];
}

export interface UpdateBookingStatusRequest {
  status: BookingStatus;
}
