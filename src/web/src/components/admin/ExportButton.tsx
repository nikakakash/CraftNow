'use client';

import { useLanguage } from '@/lib/i18n';

interface ExportButtonProps {
  exporting: boolean;
  onClick: () => void;
}

export function ExportButton({ exporting, onClick }: ExportButtonProps) {
  const { t } = useLanguage();

  return (
    <button
      onClick={onClick}
      disabled={exporting}
      className="px-4 py-2 rounded-lg text-sm bg-amber-500 text-white hover:bg-amber-600 disabled:opacity-50 transition-colors"
    >
      {exporting ? t('admin.exporting') : t('admin.exportCsv')}
    </button>
  );
}
