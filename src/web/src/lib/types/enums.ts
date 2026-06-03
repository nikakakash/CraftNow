// Numeric enums mirror backend CraftNow.API.Models.Enums. Keep values in sync
// with the server — they travel over the wire as integers.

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
  Offered = 4,
  Declined = 5,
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

export enum ReferralStatus {
  Active = 1,
  Redeemed = 2,
  Expired = 3,
}

export enum QuoteStatus {
  Draft = 1,
  Sent = 2,
  Accepted = 3,
  Rejected = 4,
  Expired = 5,
}

export enum PaymentStatus {
  Pending = 1,
  Paid = 2,
  Failed = 3,
  Refunded = 4,
  Cancelled = 5,
  PayInPerson = 10,
}

export enum CreditTransactionType {
  Purchase = 1,
  Unlock = 2,
  AdminGrant = 3,
  AdminDeduct = 4,
  Refund = 5,
}

export enum CreditPackType {
  Starter = 1,
  Standard = 2,
  Pro = 3,
}

export enum CreditPurchaseStatus {
  Pending = 1,
  Paid = 2,
  Failed = 3,
}
