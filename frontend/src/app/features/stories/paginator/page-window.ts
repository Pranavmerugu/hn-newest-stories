import { PAGINATION } from '../../../core/constants/app.constants';

export type PageItem = { kind: 'page'; page: number } | { kind: 'gap'; id: string };

/**
 * Page buttons to show: first, last, and `siblings` either side of the current page, with gaps
 * collapsed into an ellipsis. A gap of exactly one page shows that page instead ("1 2 3", not "1 … 3").
 *
 * e.g. current 6 of 20 → 1 … 5 6 7 … 20
 */
export function buildPageWindow(
  current: number,
  total: number,
  siblings: number = PAGINATION.siblingCount,
): PageItem[] {
  if (total < 1) {
    return [];
  }

  const visible = new Set<number>([1, total]);
  for (let page = current - siblings; page <= current + siblings; page++) {
    if (page >= 1 && page <= total) {
      visible.add(page);
    }
  }

  const sorted = [...visible].sort((a, b) => a - b);
  const items: PageItem[] = [];

  sorted.forEach((page, index) => {
    const previous = sorted[index - 1];
    if (previous !== undefined) {
      if (page - previous === 2) {
        items.push({ kind: 'page', page: previous + 1 });
      } else if (page - previous > 2) {
        items.push({ kind: 'gap', id: `gap-${previous}-${page}` });
      }
    }
    items.push({ kind: 'page', page });
  });

  return items;
}
