export enum TradeType {
  Plumber = 1,
  Electrician = 2,
  Carpenter = 3,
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
  description: string;
  budget?: number;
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
  craftsmanWhatsApp: string;
  craftsmanRating: number;
  price: number;
  message: string;
  status: BidStatus;
  createdAt: string;
}

export interface CreateJobRequestDto {
  tradeType: TradeType;
  description: string;
  budget?: number;
  address?: string;
  urgency: UrgencyLevel;
  contactPhone?: string;
  imageUrls?: string[];
}

export interface CreateBidRequest {
  price: number;
  message: string;
}

export interface CreateReviewRequest {
  rating: number;
  comment?: string;
  bookingId?: string;
  jobRequestId?: string;
}
