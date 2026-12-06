import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Paginator } from './paginator';

describe('Paginator', () => {
  let fixture: ComponentFixture<Paginator>;
  let element: HTMLElement;
  let pageChanges: number[];
  let sizeChanges: number[];

  async function render(page: number, totalPages: number, pageSize = 20) {
    fixture = TestBed.createComponent(Paginator);
    fixture.componentRef.setInput('page', page);
    fixture.componentRef.setInput('totalPages', totalPages);
    fixture.componentRef.setInput('pageSize', pageSize);
    fixture.componentRef.setInput('pageSizeOptions', [10, 20, 50]);
    pageChanges = [];
    sizeChanges = [];
    fixture.componentInstance.pageChange.subscribe((p) => pageChanges.push(p));
    fixture.componentInstance.pageSizeChange.subscribe((s) => sizeChanges.push(s));
    await fixture.whenStable();
    element = fixture.nativeElement;
  }

  /** Finds a button by exact aria-label ("Page 10") or by its visible text ("Previous"). */
  const button = (name: string) =>
    [...element.querySelectorAll('button')].find(
      (b) =>
        b.getAttribute('aria-label') === name ||
        (!b.hasAttribute('aria-label') && b.textContent?.includes(name)),
    )!;

  it('is a labelled navigation landmark with the current page marked', async () => {
    await render(3, 10);

    expect(element.querySelector('nav')?.getAttribute('aria-label')).toBe('Pagination');
    const current = element.querySelector('[aria-current="page"]');
    expect(current?.textContent?.trim()).toBe('3');
  });

  it('disables Previous on the first page and Next on the last', async () => {
    await render(1, 3);
    expect(button('Previous').disabled).toBe(true);
    expect(button('Next').disabled).toBe(false);

    await render(3, 3);
    expect(button('Previous').disabled).toBe(false);
    expect(button('Next').disabled).toBe(true);
  });

  it('emits the target page for Previous, Next and numbered buttons', async () => {
    await render(5, 10);

    button('Previous').click();
    button('Next').click();
    button('Page 10').click();

    expect(pageChanges).toEqual([4, 6, 10]);
  });

  it('does not emit when the current page is clicked', async () => {
    await render(2, 5);

    button('Page 2').click();

    expect(pageChanges).toEqual([]);
  });

  it('uses real buttons so Enter and Space work without extra key handling', async () => {
    await render(2, 5);

    const pageButtons = element.querySelectorAll('nav button');
    pageButtons.forEach((b) => expect(b.tagName).toBe('BUTTON'));
    expect(pageButtons.length).toBeGreaterThan(2);
  });

  it('collapses long ranges with an ellipsis hidden from screen readers', async () => {
    await render(6, 20);

    const gaps = element.querySelectorAll('.paginator__gap');
    expect(gaps.length).toBe(2);
    gaps.forEach((g) => expect(g.getAttribute('aria-hidden')).toBe('true'));
  });

  it('hides page navigation for a single page but keeps the page-size picker', async () => {
    await render(1, 1);

    expect(element.querySelector('nav')).toBeNull();
    expect(element.querySelector('select')).not.toBeNull();
  });

  it('emits the chosen page size', async () => {
    await render(1, 3);
    const select = element.querySelector('select')!;

    expect(select.value).toBe('20');
    select.value = '50';
    select.dispatchEvent(new Event('change'));

    expect(sizeChanges).toEqual([50]);
  });
});
