'use client';

import { useState, useEffect } from 'react';
import { api } from '@/lib/api';
import { useLanguage } from '@/lib/i18n';
import { useErrorMessage } from '@/lib/i18n';
import { Button } from '@/components/ui/Button';
import { Spinner } from '@/components/ui/Spinner';
import { Kicker } from '@/components/editorial/Kicker';
import { CreditPurchaseModal } from '@/components/credits/CreditPurchaseModal';
import { Coins, ArrowUpRight, ArrowDownRight, Gift } from 'lucide-react';
import type { CreditTransactionDto } from '@/lib/types';
import { CreditTransactionType } from '@/lib/types';

export function CraftsmanCreditsTab() {
  const { t } = useLanguage();
  const errMsg = useErrorMessage();
  const [balance, setBalance] = useState<number | null>(null);
  const [freeStage, setFreeStage] = useState(false);
  const [transactions, setTransactions] = useState<CreditTransactionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [txPage, setTxPage] = useState(1);
  const [hasMoreTx, setHasMoreTx] = useState(false);
  const [loadingMore, setLoadingMore] = useState(false);
  const [showPurchaseModal, setShowPurchaseModal] = useState(false);
  const [error, setError] = useState('');

  const PAGE_SIZE = 20;

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const [bal, txs] = await Promise.all([
          api.credits.balance(),
          api.credits.transactions(1, PAGE_SIZE),
        ]);
        if (cancelled) return;
        setBalance(bal.balance);
        setFreeStage(!!bal.freeStage);
        setTransactions(txs);
        setHasMoreTx(txs.length === PAGE_SIZE);
      } catch (err) {
        if (!cancelled) setError(errMsg(err));
      } finally {
        if (!cancelled) setLoading(false);
      }
    })();
    return () => { cancelled = true; };
  }, [errMsg]);

  const loadMoreTx = async () => {
    setLoadingMore(true);
    try {
      const next = txPage + 1;
      const more = await api.credits.transactions(next, PAGE_SIZE);
      setTransactions((prev) => [...prev, ...more]);
      setTxPage(next);
      setHasMoreTx(more.length === PAGE_SIZE);
    } catch (err) {
      setError(errMsg(err));
    } finally {
      setLoadingMore(false);
    }
  };

  const txTypeLabel = (type: CreditTransactionType) => {
    switch (type) {
      case CreditTransactionType.Purchase: return t('credits.transactionPurchase');
      case CreditTransactionType.Unlock: return t('credits.transactionUnlock');
      case CreditTransactionType.AdminGrant: return t('credits.transactionAdminGrant');
      case CreditTransactionType.AdminDeduct: return t('credits.transactionAdminDeduct');
      case CreditTransactionType.Refund: return t('credits.transactionRefund');
      default: return '';
    }
  };

  if (loading) {
    return (
      <div className="flex justify-center py-16">
        <Spinner size="lg" />
      </div>
    );
  }

  return (
    <div className="space-y-8">
      {error && (
        <p role="alert" className="text-sm text-red-600 dark:text-red-400">{error}</p>
      )}

      {/* Balance card — or free stage banner */}
      {freeStage ? (
        <div
          className="flex items-center gap-5 rounded-2xl p-8"
          style={{
            border: '1px solid var(--accent)',
            background: 'var(--paper-warm)',
          }}
        >
          <Gift className="w-10 h-10 shrink-0" style={{ color: 'var(--accent)' }} />
          <div>
            <div className="serif text-xl mb-1" style={{ letterSpacing: '-0.02em' }}>
              {t('credits.freeStageTitle')}
            </div>
            <p className="text-sm" style={{ opacity: 0.7 }}>
              {t('credits.freeStageDesc')}
            </p>
          </div>
        </div>
      ) : (
        <div
          className="flex items-center justify-between rounded-2xl p-8"
          style={{
            border: '1px solid var(--line-soft)',
            background: 'var(--paper-warm)',
          }}
        >
          <div>
            <Kicker className="mb-2">{t('credits.balance')}</Kicker>
            <div className="flex items-center gap-3">
              <Coins className="w-8 h-8" style={{ color: 'var(--accent)' }} />
              <span
                className="serif"
                style={{ fontSize: 56, lineHeight: 0.95, letterSpacing: '-0.035em' }}
              >
                {balance ?? 0}
              </span>
            </div>
          </div>
          <Button variant="primary" onClick={() => setShowPurchaseModal(true)}>
            {t('credits.buy')}
          </Button>
        </div>
      )}

      {/* Transaction history */}
      <div>
        <Kicker className="mb-4">{t('credits.transactionHistory')}</Kicker>

        {transactions.length === 0 ? (
          <p className="text-sm py-8 text-center" style={{ opacity: 0.55 }}>
            {t('credits.noTransactions')}
          </p>
        ) : (
          <div className="flex flex-col">
            {transactions.map((tx) => {
              const isPositive = tx.amount > 0;
              return (
                <div
                  key={tx.id}
                  className="flex items-center justify-between py-4"
                  style={{ borderBottom: '1px solid var(--line-soft)' }}
                >
                  <div className="flex items-center gap-3">
                    <div
                      className="w-8 h-8 rounded-full flex items-center justify-center shrink-0"
                      style={{
                        background: isPositive
                          ? 'rgba(34, 197, 94, 0.1)'
                          : 'rgba(239, 68, 68, 0.1)',
                      }}
                    >
                      {isPositive ? (
                        <ArrowDownRight className="w-4 h-4 text-green-600" />
                      ) : (
                        <ArrowUpRight className="w-4 h-4 text-red-500" />
                      )}
                    </div>
                    <div>
                      <div className="text-sm font-medium">
                        {txTypeLabel(tx.type)}
                      </div>
                      {tx.description && (
                        <div className="text-xs mt-0.5 ugc-text" style={{ opacity: 0.55 }}>
                          {tx.description}
                        </div>
                      )}
                    </div>
                  </div>
                  <div className="text-right">
                    <div
                      className="text-sm font-semibold"
                      style={{
                        color: isPositive ? '#16a34a' : '#ef4444',
                      }}
                    >
                      {isPositive ? '+' : ''}{tx.amount}
                    </div>
                    <div className="font-mono text-[10px] mt-0.5" style={{ opacity: 0.45 }}>
                      {new Date(tx.createdAt).toLocaleDateString()}
                    </div>
                  </div>
                </div>
              );
            })}

            {hasMoreTx && (
              <div className="flex justify-center pt-4">
                <Button
                  variant="secondary"
                  size="sm"
                  onClick={loadMoreTx}
                  loading={loadingMore}
                  disabled={loadingMore}
                >
                  {t('jobs.loadMore')}
                </Button>
              </div>
            )}
          </div>
        )}
      </div>

      <CreditPurchaseModal
        isOpen={showPurchaseModal}
        onClose={() => setShowPurchaseModal(false)}
      />
    </div>
  );
}
