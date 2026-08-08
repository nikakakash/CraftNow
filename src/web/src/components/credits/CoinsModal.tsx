"use client";

import { Modal } from "@/components/ui/Modal";
import { Button } from "@/components/ui/Button";
import { useLanguage } from "@/lib/i18n";
import { Coins, Check } from "lucide-react";

interface CoinsModalProps {
  isOpen: boolean;
  onClose: () => void;
  balance: number | null;
  /**
   * Cheapest and dearest accept, both served by the API. The real cost of any one job is
   * value-scaled by the client's budget, so this modal states a range rather than pretending
   * there is a single price.
   */
  minAcceptCost?: number;
  maxAcceptCost?: number;
  /** Opens the purchase flow. */
  onBuy: () => void;
}

/**
 * Plain-language explainer for the Coins system, opened from the navbar badge.
 * Tells a craftsman what coins are, how they're spent, and shows their balance.
 */
export function CoinsModal({ isOpen, onClose, balance, minAcceptCost = 0, maxAcceptCost = 0, onBuy }: CoinsModalProps) {
  const { t } = useLanguage();

  const bullets = [
    t("credits.coinsBullet1"),
    t("credits.coinsBullet2"),
    t("credits.coinsBullet3")
      .replace("{min}", String(minAcceptCost))
      .replace("{max}", String(maxAcceptCost)),
    t("credits.coinsBullet4"),
  ];

  return (
    <Modal isOpen={isOpen} onClose={onClose} title={t("credits.coinsTitle")}>
      {/* Balance */}
      <div
        className="flex items-center justify-between rounded-[12px] px-4 py-3 mb-5"
        style={{ border: "1px solid var(--line-soft)", background: "var(--paper-warm)" }}
      >
        <span className="text-sm" style={{ color: "var(--muted)" }}>
          {t("credits.balance")}
        </span>
        <span
          className="inline-flex items-center gap-1.5 font-semibold"
          style={{ color: "var(--accent)", fontSize: 20 }}
        >
          <Coins className="w-5 h-5" />
          {balance ?? "—"}
        </span>
      </div>

      <p className="text-sm mb-4" style={{ color: "var(--ink)", opacity: 0.8, lineHeight: 1.6 }}>
        {t("credits.coinsIntro")}
      </p>

      <ul className="flex flex-col gap-2.5 mb-6">
        {bullets.map((b, i) => (
          <li key={i} className="flex items-start gap-2.5 text-sm" style={{ color: "var(--ink)", opacity: 0.85, lineHeight: 1.5 }}>
            <Check className="w-4 h-4 mt-0.5 shrink-0" style={{ color: "var(--accent)" }} />
            <span>{b}</span>
          </li>
        ))}
      </ul>

      <div className="flex items-center gap-3">
        <Button variant="primary" size="md" onClick={onBuy}>
          {t("credits.buyMore")}
        </Button>
        <button
          onClick={onClose}
          className="text-sm font-medium transition-opacity hover:opacity-60 bg-transparent border-0 cursor-pointer"
          style={{ color: "var(--ink)" }}
        >
          {t("credits.coinsGotIt")}
        </button>
      </div>
    </Modal>
  );
}
