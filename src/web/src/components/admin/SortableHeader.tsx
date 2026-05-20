'use client';

interface SortableHeaderProps {
  label: string;
  field: string;
  currentSort?: string;
  currentDir?: string;
  onSort: (field: string, dir: string | undefined) => void;
  className?: string;
}

export function SortableHeader({
  label,
  field,
  currentSort,
  currentDir,
  onSort,
  className = '',
}: SortableHeaderProps) {
  const active = currentSort === field;

  const handleClick = () => {
    if (!active) {
      onSort(field, 'asc');
    } else if (currentDir === 'asc') {
      onSort(field, 'desc');
    } else {
      onSort(field, undefined);
    }
  };

  return (
    <th
      onClick={handleClick}
      className={`text-left py-3 px-4 bg-stone-50 dark:bg-stone-800 cursor-pointer select-none hover:bg-stone-100 dark:hover:bg-stone-700 transition-colors ${className}`}
    >
      <span className="inline-flex items-center gap-1">
        {label}
        <span className="text-[10px] text-stone-400 dark:text-stone-500">
          {active && currentDir === 'asc' && '▲'}
          {active && currentDir === 'desc' && '▼'}
          {!active && '⇅'}
        </span>
      </span>
    </th>
  );
}
