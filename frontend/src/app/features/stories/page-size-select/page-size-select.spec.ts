import { TestBed } from '@angular/core/testing';
import { PageSizeSelect } from './page-size-select';

describe('PageSizeSelect', () => {
  async function render(pageSize: number) {
    const fixture = TestBed.createComponent(PageSizeSelect);
    fixture.componentRef.setInput('pageSize', pageSize);
    fixture.componentRef.setInput('options', [10, 20, 50]);
    const emitted: number[] = [];
    fixture.componentInstance.pageSizeChange.subscribe((size) => emitted.push(size));
    await fixture.whenStable();
    return { element: fixture.nativeElement as HTMLElement, emitted };
  }

  it('has a visible label tied to the select and shows the current size', async () => {
    const { element } = await render(20);

    const select = element.querySelector('select')!;
    expect(element.querySelector(`label[for="${select.id}"]`)?.textContent).toContain('Per page');
    expect(select.value).toBe('20');
  });

  it('emits the chosen page size', async () => {
    const { element, emitted } = await render(20);
    const select = element.querySelector('select')!;

    select.value = '50';
    select.dispatchEvent(new Event('change'));

    expect(emitted).toEqual([50]);
  });
});
