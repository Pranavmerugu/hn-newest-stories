import { TestBed } from '@angular/core/testing';
import { SearchBox } from './search-box';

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
    expect(element.querySelector(`label[for="${input.id}"]`)?.textContent).toContain(
      'Find in titles',
    );
  });

  it('explains the plain-word matching in a hint linked to the input', async () => {
    const { element } = await render();

    const hintId = element.querySelector('input')!.getAttribute('aria-describedby')!;
    expect(element.querySelector(`#${hintId}`)?.textContent).toContain(
      'all your words, in any order',
    );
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
