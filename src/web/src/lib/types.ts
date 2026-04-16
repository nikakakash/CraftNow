export enum TradeType {
  Plumber = 1,
  Electrician = 2,
  Carpenter = 3,
  DrainCleaning = 4,
  Handyman = 5,
  HVAC = 6,
  Finisher = 7,
}

export enum BookingStatus {
  Pending = 1,
  Accepted = 2,
  Rejected = 3,
  Completed = 4,
  Cancelled = 5,
}

export enum JobRequestStatus {
  Open = 1,
  InProgress = 2,
  Completed = 3,
  Cancelled = 4,
}

export enum BidStatus {
  Pending = 1,
  Accepted = 2,
  Rejected = 3,
}

export enum UserRole {
  Customer = 1,
  Craftsman = 2,
  Admin = 3,
}

export enum VerificationStatus {
  None = 0,
  Pending = 1,
  Approved = 2,
  Denied = 3,
}

export enum UrgencyLevel {
  Flexible = 1,
  Within3Days = 2,
  Urgent = 3,
}

export interface AuthResponse {
  userId: string;
  fullName: string;
  role: UserRole;
  token: string;
}

export interface LoginRequest {
  phoneOrEmail: string;
  password: string;
}

export interface RegisterRequest {
  firstName: string;
  lastName: string;
  phoneNumber: string;
  email?: string;
  password: string;
  role: UserRole;
  trades?: TradeType[];
  bio?: string;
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
  portfolioUrls: string[];
  isVerified: boolean;
  availabilitySchedule?: string;
}

export interface PaginatedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface UpdateProfileRequest {
  firstName?: string;
  lastName?: string;
  bio?: string;
  city?: string;
  phoneNumber?: string;
  profilePhotoUrl?: string;
  trades?: TradeType[];
  availabilityNote?: string;
  portfolioUrls?: string[];
  verificationDocumentUrl?: string;
  availabilitySchedule?: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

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

export interface CreateReviewRequest {
  rating: number;
  comment?: string;
  bookingId?: string;
  jobRequestId?: string;
}

export interface ReviewDto {
  id: string;
  reviewerName: string;
  rating: number;
  comment?: string;
  createdAt: string;
}

// ===== ADMIN TYPES =====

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

// ===== MESSAGING TYPES =====

export interface ConversationDto {
  id: string;
  otherUserId: string;
  otherUserName: string;
  otherUserPhoto?: string;
  lastMessage?: string;
  lastMessageAt: string;
  unreadCount: number;
}

export interface MessageDto {
  id: string;
  senderId: string;
  senderName: string;
  content: string;
  createdAt: string;
  isRead: boolean;
}

export interface SendMessageRequest {
  recipientId: string;
  content: string;
}

export interface AvailableSlot {
  dayOfWeek: number;
  startTime: string;
  endTime: string;
}
