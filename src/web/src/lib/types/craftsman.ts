import type { TradeType } from './enums';

export interface CraftsmanProfile {
  id: string;
  fullName: string;
  phoneNumber: string;
  whatsAppLink: string;
  city: string;
  trades: TradeType[];
  bio?: string;
  profilePhotoUrl?: string;
  isAvailable: boolean;
  availabilityNote?: string;
  averageRating: number;
  reviewCount: number;
  portfolioUrls: string[];
  isVerified: boolean;
  /**
   * JSON-stringified <see cref="AvailableSlot"/> array. The craftsman profile
   * stores the schedule as a blob on ApplicationUser; deserialize with JSON.parse.
   */
  availabilitySchedule?: string;
}
