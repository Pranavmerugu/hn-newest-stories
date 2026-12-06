import { TestBed } from '@angular/core/testing';
import { EmptyState } from './empty-state';
import { ErrorState } from './error-state';

describe('EmptyState', () => {
  async function render(search: string) {
    const fixture = TestBed.createComponent(EmptyState);
    fixture.componentRef.setInput('search', search);
    let cleared = 0;
    fixture.componentInstance.clearSearch.subscribe(() => cleared++);
    await fixture.whenStable();
    return { element: fixture.nativeElement as HTMLElement, cleared: () => cleared };
  }

  it('explains what matched nothing and offers to clear the search', async () => {
    const { element, cleared } = await render('rust db');

    expect(element.textContent).toContain('contain all of “rust db”');
    element.querySelector('button')!.click();
    expect(cleared()).toBe(1);
  });

  it('has no clear button when there is no search', async () => {
    const { element } = await render('');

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
