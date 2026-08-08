import type { TradeType } from './enums';

/**
 * One pin on the craftsmen discovery map. Lightweight by design — the map
 * renders all matching pins in one request, so we trim to what the popup + icon
 * actually need. Coordinates are server-jittered to ~250m (see
 * <c>MapCoordJitter</c>); never the craftsman's exact address.
 */
export interface CraftsmanMapPin {
  id: string;
  fullName: string;
  profilePhotoUrl?: string | null;
  trades: TradeType[];
  averageRating: number;
  reviewCount: number;
  isVerified: boolean;
  isAvailable: boolean;
  latitude: number;
  longitude: number;
  /** "static" = workshop pin (always shown). "live" = GPS pin (online only). */
  pinType: 'static' | 'live';
}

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
  /**
   * Review counts per star, index 0 = 1★ .. index 4 = 5★. Computed server-side
   * because reviews are paginated — the client only holds one page and cannot
   * derive the full histogram itself.
   */
  ratingBreakdown: number[];
  portfolioUrls: string[];
  isVerified: boolean;
  /**
   * Craftsman's self-declared hourly rate in GEL. Undefined/null when not
   * set — UI omits the price chip rather than falling back to a fake default.
   * Bounded 0-10000 server-side.
   */
  hourlyRate?: number | null;
  /**
   * JSON-stringified <see cref="AvailableSlot"/> array. The craftsman profile
   * stores the schedule as a blob on ApplicationUser; deserialize with JSON.parse.
   */
  availabilitySchedule?: string;
  /**
   * Enum name: "Off" | "Static" | "Live". Drives the "Go online" toggle in
   * the navbar and the 3-way radio in settings.
   */
  mapPresenceMode?: 'Off' | 'Static' | 'Live';
}
