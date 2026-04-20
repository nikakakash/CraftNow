import type { ReferralStatus } from './enums';

export interface ReferralCodeDto {
  code: string;
  rewardAmount: number;
  currency: string;
  status: ReferralStatus;
  createdAt: string;
  redeemedAt?: string | null;
}
