import { buildPageWindow, PageItem } from './page-window';

/** Renders items compactly: pages as numbers, gaps as "…". */
const render = (items: PageItem[]) =>
  items.map((i) => (i.kind === 'page' ? String(i.page) : '…')).join(' ');

describe('buildPageWindow', () => {
  it.each([
    [1, 1, '1'],
    [1, 3, '1 2 3'],
    [1, 10, '1 2 … 10'],
    [6, 20, '1 … 5 6 7 … 20'],
    [20, 20, '1 … 19 20'],
    [3, 10, '1 2 3 4 … 10'], // gap of one page (2) is shown, not collapsed
    [4, 7, '1 2 3 4 5 6 7'],
  ])('page %i of %i → %s', (current, total, expected) => {
    expect(render(buildPageWindow(current, total))).toBe(expected);
  });

  it('returns nothing when there are no pages', () => {
    expect(buildPageWindow(1, 0)).toEqual([]);
  });

  it('respects a wider sibling count', () => {
    expect(render(buildPageWindow(10, 20, 2))).toBe('1 … 8 9 10 11 12 … 20');
  });

  it('keeps gap ids unique for tracking', () => {
    const gaps = buildPageWindow(10, 20).filter((i) => i.kind === 'gap');

    expect(new Set(gaps.map((g) => (g.kind === 'gap' ? g.id : ''))).size).toBe(gaps.length);
  });
});
