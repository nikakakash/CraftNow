"use client";

import { useState } from "react";
import { Modal } from "@/components/ui/Modal";
import { Button } from "@/components/ui/Button";
import { api } from "@/lib/api";
import { useLanguage } from "@/lib/i18n";
import { useErrorMessage } from "@/lib/i18n";
import type { JobRequestDto, UnlockJobResponse } from "@/lib/types";
import { Lock, Coins } from "lucide-react";

interface UnlockConfirmModalProps {
  isOpen: boolean;
  onClose: () => void;
  job: JobRequestDto;
  currentBalance: number;
  onUnlocked: (response: UnlockJobResponse) => void;
  onBuyCredits: () => void;
}

export function UnlockConfirmModal({
  isOpen,
  onClose,
  job,
  currentBalance,
  onUnlocked,
  onBuyCredits,
}: UnlockConfirmModalProps) {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  const cost = job.creditsToUnlock ?? 0;
  const canAfford = currentBalance >= cost;

  const handleUnlock = async () => {
    setLoading(true);
    setError("");
    try {
      const result = await api.credits.unlock(job.id);
      window.dispatchEvent(new Event('credits-updated'));
      onUnlocked(result);
      onClose();
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <Modal isOpen={isOpen} onClose={onClose} title={t("credits.unlockConfirm")}>
      <div className="space-y-5">
        {/* Job preview */}
        <div className="border border-[var(--line-soft)] rounded-lg p-4 space-y-2">
          <div className="flex items-center gap-2">
            <Lock className="w-4 h-4 text-[var(--muted)]" />
            <span className="font-mono text-xs uppercase tracking-widest opacity-55">
              {t("jobs.locked")}
            </span>
          </div>
          <p className="text-sm text-[var(--muted)]">
            {job.description}
          </p>
          {job.address && (
            <p className="text-xs text-[var(--muted)]">{job.address}</p>
          )}
        </div>

        {/* Cost info */}
        <div className="flex items-center justify-between px-1">
          <div className="flex items-center gap-2">
            <Coins className="w-4 h-4 text-[var(--accent)]" />
            <span className="text-sm font-medium">
              {t("credits.unlockConfirmDesc").replace("{count}", String(cost))}
            </span>
          </div>
        </div>

        {/* Balance display */}
        <div className="flex items-center justify-between bg-[var(--paper-warm)] dark:bg-stone-800 rounded-lg p-3">
          <span className="text-sm text-[var(--muted)]">
            {t("credits.balance")}:
          </span>
          <span className={`text-lg font-semibold ${canAfford ? "text-green-600 dark:text-green-400" : "text-red-600 dark:text-red-400"}`}>
            {currentBalance}
          </span>
        </div>

        {error && (
          <p role="alert" className="text-sm text-red-600 dark:text-red-400">{error}</p>
        )}

        {/* Actions */}
        <div className="flex gap-3">
          {canAfford ? (
            <>
              <Button variant="secondary" className="flex-1" onClick={onClose}>
                {t("common.cancel")}
              </Button>
              <Button
                variant="primary"
                className="flex-1"
                onClick={handleUnlock}
                disabled={loading}
              >
                {loading ? "..." : `${t("credits.unlock")} · ${cost}`}
              </Button>
            </>
          ) : (
            <>
              <Button variant="secondary" className="flex-1" onClick={onClose}>
                {t("common.cancel")}
              </Button>
              <Button
                variant="primary"
                className="flex-1"
                onClick={onBuyCredits}
              >
                {t("credits.buyMore")}
              </Button>
            </>
          )}
        </div>

        {!canAfford && (
          <p className="text-sm text-red-600 dark:text-red-400 text-center">
            {t("credits.insufficientBalance")
              .replace("{needed}", String(cost))
              .replace("{have}", String(currentBalance))}
          </p>
        )}
      </div>
    </Modal>
  );
}
