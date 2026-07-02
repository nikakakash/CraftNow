"use client";

import { useState } from "react";
import { Modal } from "@/components/ui/Modal";
import { Button } from "@/components/ui/Button";
import { api } from "@/lib/api";
import { useLanguage } from "@/lib/i18n";
import { CreditPackType } from "@/lib/types";
import type { CreditPackInfoDto } from "@/lib/types";
import { useErrorMessage } from "@/lib/i18n";

interface CreditPurchaseModalProps {
  isOpen: boolean;
  onClose: () => void;
  packs?: CreditPackInfoDto[];
}

export function CreditPurchaseModal({
  isOpen,
  onClose,
  packs: propPacks,
}: CreditPurchaseModalProps) {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const [loading, setLoading] = useState<CreditPackType | null>(null);
  const [error, setError] = useState("");

  const defaultPacks: CreditPackInfoDto[] = [
    { pack: CreditPackType.Starter, name: "Starter", priceGel: 20, credits: 15, perCredit: 1.33 },
    { pack: CreditPackType.Standard, name: "Standard", priceGel: 55, credits: 45, perCredit: 1.22 },
    { pack: CreditPackType.Pro, name: "Pro", priceGel: 110, credits: 100, perCredit: 1.1 },
  ];

  const packs = propPacks ?? defaultPacks;

  const handlePurchase = async (pack: CreditPackType) => {
    setLoading(pack);
    setError("");
    try {
      const result = await api.credits.purchase(pack);
      if (result.requiresPayment && result.checkoutUrl) {
        const url = result.checkoutUrl;
        if (!url.startsWith("https://") && !url.startsWith("http://")) {
          throw new Error("Invalid checkout URL");
        }
        window.location.href = url;
      } else {
        window.dispatchEvent(new Event('credits-updated'));
        onClose();
      }
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(null);
    }
  };

  const packNameKey = (pack: CreditPackType) => {
    switch (pack) {
      case CreditPackType.Starter: return t("credits.packStarter");
      case CreditPackType.Standard: return t("credits.packStandard");
      case CreditPackType.Pro: return t("credits.packPro");
      default: return "";
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title={t("credits.packs")}>
      <div className="space-y-4">
        {error && (
          <p role="alert" className="text-sm text-red-600 dark:text-red-400">{error}</p>
        )}

        <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
          {packs.map((pack) => (
            <div
              key={pack.pack}
              className="border border-[var(--line-soft)] rounded-lg p-4 flex flex-col items-center gap-3 hover:border-[var(--accent)] transition-colors"
            >
              <span className="font-mono text-xs uppercase tracking-widest opacity-55">
                {packNameKey(pack.pack)}
              </span>
              <span className="text-3xl font-serif font-semibold">
                {pack.credits}
              </span>
              <span className="text-sm text-[var(--muted)]">
                {t("credits.balance").toLowerCase()}
              </span>
              <span className="text-lg font-semibold">
                {pack.priceGel} <span className="text-sm">GEL</span>
              </span>
              <span className="text-xs text-[var(--muted)]">
                {pack.perCredit.toFixed(2)} GEL / {t("credits.perCredit")}
              </span>
              <Button
                variant="primary"
                size="sm"
                className="w-full mt-2"
                onClick={() => handlePurchase(pack.pack)}
                disabled={loading !== null}
              >
                {loading === pack.pack ? "..." : t("credits.buy")}
              </Button>
            </div>
          ))}
        </div>
      </div>
    </Modal>
  );
}
