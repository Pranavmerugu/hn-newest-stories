import { TestBed } from '@angular/core/testing';
import { AuthorFilter } from './author-filter/author-filter';
import { SearchBox } from './search-box/search-box';

describe('SearchBox', () => {
  async function render(value = '') {
    const fixture = TestBed.createComponent(SearchBox);
    fixture.componentRef.setInput('value', value);
    const emitted: string[] = [];
    fixture.componentInstance.valueChange.subscribe((v) => emitted.push(v));
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, emitted };
  }

  it('has a visible label associated with the input', async () => {
    const { element } = await render();

    const input = element.querySelector('input')!;
    expect(element.querySelector(`label[for="${input.id}"]`)?.textContent).toContain('Find in titles');
  });

  it('emits on every keystroke (debouncing is the page’s job)', async () => {
    const { element, emitted } = await render();
    const input = element.querySelector('input')!;

    input.value = 'ru';
    input.dispatchEvent(new Event('input'));
    input.value = 'rust';
    input.dispatchEvent(new Event('input'));

    expect(emitted).toEqual(['ru', 'rust']);
  });

  it('shows a clear button only when there is text, and Escape also clears', async () => {
    const { element, emitted, fixture } = await render();
    expect(element.querySelector('.field__clear')).toBeNull();

    fixture.componentRef.setInput('value', 'rust');
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('.field__clear')!.click();
    element.querySelector('input')!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));

    expect(emitted).toEqual(['', '']);
  });

  it('limits input to the API maximum', async () => {
    const { element } = await render();

    expect(element.querySelector('input')!.getAttribute('maxlength')).toBe('100');
  });
});

describe('AuthorFilter', () => {
  async function render(selected = '', authors: string[] = ['alice', 'bob']) {
    const fixture = TestBed.createComponent(AuthorFilter);
    fixture.componentRef.setInput('selected', selected);
    fixture.componentRef.setInput('authors', authors);
    const selectedAuthors: string[] = [];
    let clearedCount = 0;
    fixture.componentInstance.authorSelected.subscribe((a) => selectedAuthors.push(a));
    fixture.componentInstance.cleared.subscribe(() => clearedCount++);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement, selectedAuthors, cleared: () => clearedCount };
  }

  async function type(fixture: { whenStable(): Promise<unknown> }, input: HTMLInputElement, value: string) {
    input.value = value;
    input.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  it('offers authors as native datalist suggestions', async () => {
    const { element } = await render('', ['alice', 'bob']);

    const input = element.querySelector('input')!;
    const options = [...element.querySelectorAll(`datalist#${input.getAttribute('list')} option`)].map((o) => o.getAttribute('value'));
    expect(options).toEqual(['alice', 'bob']);
  });

  it('applies the trimmed author on submit (Enter) and not while typing', async () => {
    const { element, fixture, selectedAuthors } = await render();
    const input = element.querySelector('input')!;

    await type(fixture, input, '  alice ');
    expect(selectedAuthors).toEqual([]);

    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    expect(selectedAuthors).toEqual(['alice']);
  });

  it('disables Apply while the input is blank', async () => {
    const { element, fixture } = await render();
    const apply = element.querySelector<HTMLButtonElement>('.field__apply')!;

    expect(apply.disabled).toBe(true);
    await type(fixture, element.querySelector('input')!, 'bob');
    expect(apply.disabled).toBe(false);
  });

  it('shows the active filter as a removable chip', async () => {
    const { element, cleared } = await render('pg');

    expect(element.querySelector('.chip')?.textContent).toContain('pg');
    expect(element.querySelector('input')).toBeNull();

    const remove = element.querySelector<HTMLButtonElement>('.chip__remove')!;
    expect(remove.getAttribute('aria-label')).toBe('Remove author filter pg');
    remove.click();
    expect(cleared()).toBe(1);
  });
});
