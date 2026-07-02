import type { CreditTransactionType, CreditPackType } from './enums';
import type { JobRequestDto } from './job';

export interface CreditBalanceDto {
  balance: number;
  updatedAt: string;
  /** When true, all jobs are free — credit UI should be hidden. */
  freeStage?: boolean;
  /** Coins charged when accepting an offer (so the UI can warn "uses N coins"). */
  offerAcceptCost?: number;
}

export interface CreditTransactionDto {
  id: string;
  amount: number;
  balanceAfter: number;
  type: CreditTransactionType;
  typeText: string;
  referenceId?: string;
  description?: string;
  createdAt: string;
}

export interface CreditPackInfoDto {
  pack: CreditPackType;
  name: string;
  priceGel: number;
  credits: number;
  perCredit: number;
}

export interface PurchaseCreditsRequest {
  pack: CreditPackType;
}

export interface PurchaseCreditsResponse {
  purchaseId: string;
  checkoutUrl?: string;
  requiresPayment: boolean;
}

export interface ReconcilePurchaseResponse {
  purchaseId: string;
  /** "paid" | "pending" | "failed" */
  status: string;
  balance: number;
  creditsGranted: number;
}

export interface UnlockJobResponse {
  alreadyUnlocked: boolean;
  creditsSpent: number;
  remainingBalance: number;
  job?: JobRequestDto;
}
