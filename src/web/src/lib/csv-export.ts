type Column<T> = {
  header: string;
  accessor: (row: T) => string | number | null | undefined;
};

function escapeCsv(value: string | number | null | undefined): string {
  if (value === null || value === undefined) return '';
  const str = String(value);
  const sanitized = /^[=+\-@\t\r]/.test(str) ? `'${str}` : str;
  if (sanitized.includes(',') || sanitized.includes('"') || sanitized.includes('\n') || sanitized.includes('\r')) {
    return `"${sanitized.replace(/"/g, '""')}"`;
  }
  return sanitized;
}

export async function exportToCsv<T>(
  fetchPage: (page: number, pageSize: number) => Promise<{ items: T[]; totalPages: number }>,
  columns: Column<T>[],
  filename: string,
  onProgress?: (loaded: number, total: number) => void,
): Promise<void> {
  const pageSize = 100;
  let currentPage = 1;
  let totalPages = 1;
  const allItems: T[] = [];

  do {
    const result = await fetchPage(currentPage, pageSize);
    allItems.push(...result.items);
    totalPages = result.totalPages;
    onProgress?.(allItems.length, totalPages * pageSize);
    currentPage++;
  } while (currentPage <= totalPages);

  const header = columns.map((c) => escapeCsv(c.header)).join(',');
  const rows = allItems.map((item) =>
    columns.map((c) => escapeCsv(c.accessor(item))).join(','),
  );

  const bom = '﻿';
  const csv = bom + [header, ...rows].join('\r\n');
  const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  a.click();
  URL.revokeObjectURL(url);
}
