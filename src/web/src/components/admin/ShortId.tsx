'use client';

import { useState } from 'react';

export function ShortId({ id }: { id: string }) {
  const [copied, setCopied] = useState(false);
  const short = id.slice(0, 8);

  const handleClick = async (e: React.MouseEvent) => {
    e.stopPropagation();
    await navigator.clipboard.writeText(id);
    setCopied(true);
    setTimeout(() => setCopied(false), 1500);
  };

  return (
    <span
      title={id}
      onClick={handleClick}
      className="font-mono text-xs text-stone-500 dark:text-stone-400 cursor-pointer select-all hover:text-amber-600 dark:hover:text-amber-400 transition-colors relative"
    >
      {short}
      {copied && (
        <span className="absolute -top-6 left-1/2 -translate-x-1/2 px-1.5 py-0.5 rounded bg-stone-800 dark:bg-stone-200 text-white dark:text-stone-800 text-[10px] whitespace-nowrap">
          Copied
        </span>
      )}
    </span>
  );
}
