import type { BidStatus, JobRequestStatus, TradeType, UrgencyLevel } from './enums';

export interface JobRequestDto {
  id: string;
  customerId: string;
  customerName: string;
  tradeType: TradeType;
  subCategory?: string;
  description: string;
  budget?: number;
  preferredDate?: string;
  address?: string;
  urgency: UrgencyLevel;
  contactPhone?: string;
  imageUrls: string[];
  status: JobRequestStatus;
  createdAt: string;
  bidCount: number;
  bids: BidDto[];
  /**
   * Geocoded from <c>address</c> at submission time. Explicitly null over the wire
   * (not omitted) when geocoding failed — use <c>!= null</c> to check both.
   */
  latitude?: number | null;
  longitude?: number | null;
  /**
   * Distance in km from the viewing craftsman's service location to this job.
   * Server-populated; the backend sends <c>null</c> (not omits) when the viewer
   * has no service coord or the job wasn't geocoded. Always guard with <c>!= null</c>.
   */
  distanceKm?: number | null;
  /** Whether the viewing craftsman has unlocked this job. Always true for job owners & admins. */
  isUnlocked?: boolean;
  /** Credits required to unlock. 0 if already unlocked. */
  creditsToUnlock?: number;
}

export interface BidDto {
  id: string;
  craftsmanId: string;
  craftsmanName: string;
  craftsmanPhone: string;
  craftsmanWhatsApp: string;
  craftsmanRating: number;
  price: number;
  message: string;
  proposedDate?: string;
  status: BidStatus;
  createdAt: string;
}

export interface CreateJobRequestDto {
  tradeType: TradeType;
  subCategory?: string;
  description: string;
  budget?: number;
  preferredDate?: string;
  address?: string;
  urgency: UrgencyLevel;
  contactPhone?: string;
  imageUrls?: string[];
}

export interface CreateBidRequest {
  price: number;
  message: string;
  proposedDate?: string;
}
