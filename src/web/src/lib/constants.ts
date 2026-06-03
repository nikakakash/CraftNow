import {
  TradeType,
  BookingStatus,
  JobRequestStatus,
  BidStatus,
} from "./types";

/**
 * Base URL of the backend API (including the /api/v1 suffix).
 * Configured via NEXT_PUBLIC_API_URL environment variable.
 * Default fallback is http://localhost:5000/api/v1 so `npm run dev` works out of the box.
 */
export const API_BASE =
  process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5000/api/v1";

/**
 * Origin of the backend (no /api/v1 suffix). Used to resolve relative upload
 * URLs like /uploads/profiles/abc.jpg. Derived from API_BASE so there is a
 * single source of truth.
 */
export const API_ORIGIN = API_BASE.replace(/\/api\/v1\/?$/, "");

export const TRADE_LABELS: Record<TradeType, string> = {
  [TradeType.Plumber]: "\u10E1\u10D0\u10DC\u10E2\u10D4\u10E5\u10DC\u10D8\u10D9\u10D8",
  [TradeType.Electrician]: "\u10D4\u10DA\u10D4\u10E5\u10E2\u10E0\u10D8\u10D9\u10D8",
  [TradeType.Carpenter]: "\u10EE\u10D8\u10E1 \u10DD\u10E1\u10E2\u10D0\u10E2\u10D8",
  [TradeType.DrainCleaning]: "\u10D9\u10D0\u10DC\u10D0\u10DA\u10D8\u10D6\u10D0\u10EA\u10D8\u10D8\u10E1 \u10D2\u10D0\u10EC\u10DB\u10D4\u10DC\u10D3\u10D0",
  [TradeType.Handyman]: "\u10E3\u10DC\u10D8\u10D5\u10D4\u10E0\u10E1\u10D0\u10DA\u10E3\u10E0\u10D8 \u10E1\u10D0\u10DB\u10E3\u10E8\u10D0\u10DD\u10D4\u10D1\u10D8",
  [TradeType.HVAC]: "\u10D2\u10D0\u10D7\u10D1\u10DD\u10D1\u10D0-\u10D2\u10D0\u10D2\u10E0\u10D8\u10DA\u10D4\u10D1\u10D0",
  [TradeType.Finisher]: "\u10DB\u10DD\u10DE\u10D8\u10E0\u10D9\u10D4\u10D7\u10D4\u10D1\u10D4\u10DA\u10D8",
};

/** Lucide icon names per trade — used by TradeIcon component */
export const TRADE_ICON_NAMES: Record<TradeType, string> = {
  [TradeType.Plumber]: "Droplets",
  [TradeType.Electrician]: "Zap",
  [TradeType.Carpenter]: "Hammer",
  [TradeType.DrainCleaning]: "Pipette",
  [TradeType.Handyman]: "Wrench",
  [TradeType.HVAC]: "Thermometer",
  [TradeType.Finisher]: "Paintbrush",
};

/** Background + stroke color per trade for icon containers */
export const TRADE_ICON_COLORS: Record<TradeType, { bg: string; stroke: string }> = {
  [TradeType.Plumber]: { bg: "bg-amber-100", stroke: "text-amber-600" },
  [TradeType.Electrician]: { bg: "bg-blue-100", stroke: "text-blue-600" },
  [TradeType.Carpenter]: { bg: "bg-red-100", stroke: "text-red-600" },
  [TradeType.DrainCleaning]: { bg: "bg-yellow-100", stroke: "text-yellow-600" },
  [TradeType.Handyman]: { bg: "bg-green-100", stroke: "text-green-600" },
  [TradeType.HVAC]: { bg: "bg-purple-100", stroke: "text-purple-600" },
  [TradeType.Finisher]: { bg: "bg-rose-100", stroke: "text-rose-600" },
};

/** Banner gradient colors per trade (for craftsman cards) */
export const TRADE_BANNER_COLORS: Record<TradeType, string> = {
  [TradeType.Plumber]: "from-amber-100 to-amber-200",
  [TradeType.Electrician]: "from-blue-100 to-blue-200",
  [TradeType.Carpenter]: "from-red-100 to-red-200",
  [TradeType.DrainCleaning]: "from-yellow-100 to-yellow-200",
  [TradeType.Handyman]: "from-green-100 to-green-200",
  [TradeType.HVAC]: "from-purple-100 to-purple-200",
  [TradeType.Finisher]: "from-rose-100 to-pink-200",
};

// Keep TRADE_ICONS for backward compatibility during migration
export const TRADE_ICONS: Record<TradeType, string> = {
  [TradeType.Plumber]: "\uD83D\uDD27",
  [TradeType.Electrician]: "\u26A1",
  [TradeType.Carpenter]: "\uD83E\uDE9A",
  [TradeType.DrainCleaning]: "\uD83D\uDEBF",
  [TradeType.Handyman]: "\uD83D\uDD28",
  [TradeType.HVAC]: "\u2744\uFE0F",
  [TradeType.Finisher]: "\uD83C\uDFA8",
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
  [BidStatus.Offered]: "\u10E8\u10D4\u10D7\u10D0\u10D5\u10D0\u10D6\u10D4\u10D1\u10D0",
  [BidStatus.Declined]: "\u10E3\u10D0\u10E0\u10E7\u10DD",
};

export const STATUS_COLORS: Record<number, string> = {
  1: "bg-amber-50 text-amber-600",
  2: "bg-green-50 text-green-600",
  3: "bg-red-50 text-red-600",
  4: "bg-green-50 text-green-600",
  5: "bg-stone-100 text-stone-500",
};

export const JOB_STATUS_COLORS: Record<JobRequestStatus, string> = {
  [JobRequestStatus.Open]: "bg-amber-50 text-amber-600",
  [JobRequestStatus.InProgress]: "bg-blue-50 text-blue-600",
  [JobRequestStatus.Completed]: "bg-green-50 text-green-600",
  [JobRequestStatus.Cancelled]: "bg-stone-100 text-stone-500",
};

export const TRADE_KEYS: Record<TradeType, string> = {
  [TradeType.Plumber]: 'plumber',
  [TradeType.Electrician]: 'electrician',
  [TradeType.Carpenter]: 'carpenter',
  [TradeType.DrainCleaning]: 'drainCleaning',
  [TradeType.Handyman]: 'handyman',
  [TradeType.HVAC]: 'hvac',
  [TradeType.Finisher]: 'finisher',
};

export const ALL_TRADES: TradeType[] = [
  TradeType.Plumber,
  TradeType.Electrician,
  TradeType.Carpenter,
  TradeType.DrainCleaning,
  TradeType.Handyman,
  TradeType.HVAC,
  TradeType.Finisher,
];

