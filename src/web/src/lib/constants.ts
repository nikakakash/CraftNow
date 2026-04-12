import {
  TradeType,
  BookingStatus,
  JobRequestStatus,
  BidStatus,
  UrgencyLevel,
} from "./types";

export const API_BASE = "http://localhost:5000/api/v1";

export const TRADE_LABELS: Record<TradeType, string> = {
  [TradeType.Plumber]: "\u10E1\u10D0\u10DC\u10E2\u10D4\u10E5\u10DC\u10D8\u10D9\u10D8",
  [TradeType.Electrician]: "\u10D4\u10DA\u10D4\u10E5\u10E2\u10E0\u10D8\u10D9\u10D8",
  [TradeType.Carpenter]: "\u10EE\u10D8\u10E1 \u10DD\u10E1\u10E2\u10D0\u10E2\u10D8",
  [TradeType.DrainCleaning]: "\u10D9\u10D0\u10DC\u10D0\u10DA\u10D8\u10D6\u10D0\u10EA\u10D8\u10D8\u10E1 \u10D2\u10D0\u10EC\u10DB\u10D4\u10DC\u10D3\u10D0",
  [TradeType.Handyman]: "\u10E3\u10DC\u10D8\u10D5\u10D4\u10E0\u10E1\u10D0\u10DA\u10E3\u10E0\u10D8 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10D4\u10D1\u10D8",
  [TradeType.HVAC]: "\u10D2\u10D0\u10D7\u10D1\u10DD\u10D1\u10D0-\u10D2\u10D0\u10D2\u10E0\u10D8\u10DA\u10D4\u10D1\u10D0",
};

export const TRADE_ICONS: Record<TradeType, string> = {
  [TradeType.Plumber]: "\uD83D\uDD27",
  [TradeType.Electrician]: "\u26A1",
  [TradeType.Carpenter]: "\uD83E\uDE9A",
  [TradeType.DrainCleaning]: "\uD83D\uDEBF",
  [TradeType.Handyman]: "\uD83D\uDD28",
  [TradeType.HVAC]: "\u2744\uFE0F",
};

export const BOOKING_STATUS_LABELS: Record<BookingStatus, string> = {
  [BookingStatus.Pending]: "\u10DB\u10DD\u10DA\u10DD\u10D3\u10D8\u10DC\u10E8\u10D8",
  [BookingStatus.Accepted]: "\u10DB\u10D8\u10E6\u10D4\u10D1\u10E3\u10DA\u10D8",
  [BookingStatus.Rejected]: "\u10E3\u10D0\u10E0\u10E7\u10DD\u10E4\u10D8\u10DA\u10D8",
  [BookingStatus.Completed]: "\u10D3\u10D0\u10E1\u10E0\u10E3\u10DA\u10D4\u10D1\u10E3\u10DA\u10D8",
  [BookingStatus.Cancelled]: "\u10D2\u10D0\u10E3\u10E5\u10DB\u10D4\u10D1\u10E3\u10DA\u10D8",
};

export const JOB_STATUS_LABELS: Record<JobRequestStatus, string> = {
  [JobRequestStatus.Open]: "\u10E6\u10D8\u10D0",
  [JobRequestStatus.InProgress]: "\u10DB\u10D8\u10DB\u10D3\u10D8\u10DC\u10D0\u10E0\u10D4",
  [JobRequestStatus.Completed]: "\u10D3\u10D0\u10E1\u10E0\u10E3\u10DA\u10D4\u10D1\u10E3\u10DA\u10D8",
  [JobRequestStatus.Cancelled]: "\u10D2\u10D0\u10E3\u10E5\u10DB\u10D4\u10D1\u10E3\u10DA\u10D8",
};

export const BID_STATUS_LABELS: Record<BidStatus, string> = {
  [BidStatus.Pending]: "\u10DB\u10DD\u10DA\u10DD\u10D3\u10D8\u10DC\u10E8\u10D8",
  [BidStatus.Accepted]: "\u10DB\u10D8\u10E6\u10D4\u10D1\u10E3\u10DA\u10D8",
  [BidStatus.Rejected]: "\u10E3\u10D0\u10E0\u10E7\u10DD\u10E4\u10D8\u10DA\u10D8",
};

export const STATUS_COLORS: Record<number, string> = {
  // BookingStatus / BidStatus / JobRequestStatus
  // Pending (1) - amber
  1: "bg-amber-500/20 text-amber-400 border border-amber-500/30",
  // Accepted (2) - emerald
  2: "bg-emerald-500/20 text-emerald-400 border border-emerald-500/30",
  // Rejected (3) - red
  3: "bg-red-500/20 text-red-400 border border-red-500/30",
  // Completed (4) - emerald
  4: "bg-emerald-500/20 text-emerald-400 border border-emerald-500/30",
  // Cancelled (5) - slate
  5: "bg-slate-500/20 text-slate-400 border border-slate-500/30",
};

// Special override for JobRequestStatus.InProgress which is 2 but should be blue
export const JOB_STATUS_COLORS: Record<JobRequestStatus, string> = {
  [JobRequestStatus.Open]: "bg-amber-500/20 text-amber-400 border border-amber-500/30",
  [JobRequestStatus.InProgress]: "bg-blue-500/20 text-blue-400 border border-blue-500/30",
  [JobRequestStatus.Completed]: "bg-emerald-500/20 text-emerald-400 border border-emerald-500/30",
  [JobRequestStatus.Cancelled]: "bg-slate-500/20 text-slate-400 border border-slate-500/30",
};

/** Maps TradeType enum values to translation key suffixes */
export const TRADE_KEYS: Record<TradeType, string> = {
  [TradeType.Plumber]: 'plumber',
  [TradeType.Electrician]: 'electrician',
  [TradeType.Carpenter]: 'carpenter',
  [TradeType.DrainCleaning]: 'drainCleaning',
  [TradeType.Handyman]: 'handyman',
  [TradeType.HVAC]: 'hvac',
};

export const ALL_TRADES: TradeType[] = [
  TradeType.Plumber,
  TradeType.Electrician,
  TradeType.Carpenter,
  TradeType.DrainCleaning,
  TradeType.Handyman,
  TradeType.HVAC,
];

export const URGENCY_LABELS: Record<UrgencyLevel, string> = {
  [UrgencyLevel.Flexible]: "მოქნილი",
  [UrgencyLevel.Within3Days]: "3 დღეში",
  [UrgencyLevel.Urgent]: "სასწრაფო",
};

export const URGENCY_COLORS: Record<UrgencyLevel, string> = {
  [UrgencyLevel.Flexible]: "bg-slate-500/20 text-slate-400 border border-slate-500/30",
  [UrgencyLevel.Within3Days]: "bg-amber-500/20 text-amber-400 border border-amber-500/30",
  [UrgencyLevel.Urgent]: "bg-red-500/20 text-red-400 border border-red-500/30",
};
