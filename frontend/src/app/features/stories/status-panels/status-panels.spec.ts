import { TestBed } from '@angular/core/testing';
import { EmptyState } from './empty-state';
import { ErrorState } from './error-state';

describe('EmptyState', () => {
  async function render(search: string, author: string) {
    const fixture = TestBed.createComponent(EmptyState);
    fixture.componentRef.setInput('search', search);
    fixture.componentRef.setInput('author', author);
    let cleared = 0;
    fixture.componentInstance.clearCriteria.subscribe(() => cleared++);
    await fixture.whenStable();
    return { element: fixture.nativeElement as HTMLElement, cleared: () => cleared };
  }

  it('explains what matched nothing and offers to clear', async () => {
    const { element, cleared } = await render('rust', 'pg');

    expect(element.textContent).toContain('titles containing “rust” among stories by pg');
    element.querySelector('button')!.click();
    expect(cleared()).toBe(1);
  });

  it('has no clear button when nothing is filtered', async () => {
    const { element } = await render('', '');

    expect(element.textContent).toContain('no new stories');
    expect(element.querySelector('button')).toBeNull();
  });
});

describe('ErrorState', () => {
  it('announces the message as an alert and emits retry', async () => {
    const fixture = TestBed.createComponent(ErrorState);
    fixture.componentRef.setInput('message', 'Hacker News is down');
    let retries = 0;
    fixture.componentInstance.retry.subscribe(() => retries++);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Hacker News is down');
    element.querySelector('button')!.click();
    expect(retries).toBe(1);
  });
});
