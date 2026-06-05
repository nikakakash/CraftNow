import type { DailyCount } from './common';

export interface AdminUserDto {
  id: string;
  fullName: string;
  email: string;
  phoneNumber: string;
  role: string;
  city: string;
  trades: number[];
  isAvailable: boolean;
  isBanned: boolean;
  isVerified: boolean;
  profilePhotoUrl?: string;
  bio?: string;
  verificationDocumentUrl?: string;
  verificationStatus: string;
  verificationDeniedReason?: string;
  createdAt: string;
  bookingsCount: number;
  jobsCount: number;
  reviewsCount: number;
  portfolioUrls?: string[];
}

export interface AdminStatsDto {
  totalUsers: number;
  totalCraftsmen: number;
  totalCustomers: number;
  totalBookings: number;
  totalJobs: number;
  totalReviews: number;
  totalBids: number;
  pendingBookings: number;
  openJobs: number;
  completedBookings: number;
  completedJobs: number;
  bookingsByStatus: Record<string, number>;
  jobsByTrade: Record<string, number>;
  recentUsers: AdminUserDto[];
}

export interface AdminUpdateUserRequest {
  role?: number;
  isBanned?: boolean;
  isVerified?: boolean;
}

export interface TopCraftsmanDto {
  id: string;
  fullName: string;
  completedBookings: number;
  openBookings: number;
  averageRating?: number | null;
  reviewCount: number;
}

export interface TradeCountDto {
  tradeId: number;
  tradeName: string;
  count: number;
}

export interface AnalyticsDto {
  days: number;
  bookingsPerDay: DailyCount[];
  jobsPerDay: DailyCount[];
  signupsPerDay: DailyCount[];
  topCraftsmen: TopCraftsmanDto[];
  bookingsByTrade: TradeCountDto[];
  grossBookingValue: number;
  grossPaidValue: number;
  pendingPayments: number;
  paidPayments: number;
}

export interface CustomerCrmDto {
  id: string;
  fullName: string;
  email?: string | null;
  phone?: string | null;
  city?: string | null;
  createdAt: string;
  lastBookingAt?: string | null;
  totalBookings: number;
  completedBookings: number;
  totalJobRequests: number;
  reviewsLeft: number;
  lifetimeSpend: number;
  currency: string;
}

export interface AuditEntryDto {
  id: string;
  adminId: string;
  adminEmail: string;
  action: string;
  targetType: string;
  targetId?: string | null;
  details?: string | null;
  ip?: string | null;
  createdAt: string;
}

/** Shape returned by GET /api/v1/admin/bookings items. */
export interface AdminBookingDto {
  id: string;
  customerName: string;
  craftsmanName: string;
  tradeType: string;
  status: string;
  description: string;
  preferredDate: string;
  createdAt: string;
  address: string;
  contactPhone: string | null;
  customerPhone: string | null;
  craftsmanPhone: string | null;
  imageUrls: string[];
}

/** Shape returned by GET /api/v1/admin/jobs items. */
export interface AdminJobDto {
  id: string;
  customerName: string;
  craftsmanName: string | null;
  tradeType: string;
  subCategory: string | null;
  status: string;
  description: string;
  budget: number | null;
  address: string;
  bidCount: number;
  createdAt: string;
  contactPhone: string | null;
  customerPhone: string | null;
  imageUrls: string[];
  urgency: string;
  bids: AdminBidDto[];
}

export interface AdminBidDto {
  id: string;
  craftsmanName: string;
  price: number;
  message: string;
  proposedDate: string | null;
  status: string;
  createdAt: string;
}

/** Shape returned by GET /api/v1/admin/reviews items. */
export interface AdminReviewDto {
  id: string;
  reviewerName: string;
  craftsmanName: string;
  rating: number;
  comment: string | null;
  createdAt: string;
}
