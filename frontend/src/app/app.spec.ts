import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { installBrowserStubs } from '../testing/memory-storage';
import { App } from './app';

describe('App shell', () => {
  beforeEach(() => {
    installBrowserStubs();
    TestBed.configureTestingModule({ imports: [App], providers: [provideRouter([])] });
  });

  afterEach(() => vi.unstubAllGlobals());

  it('renders the masthead, skip link and main landmark', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('.masthead__title')?.textContent).toContain('The Newest');
    expect(element.querySelector('a.skip-link')?.getAttribute('href')).toBe('#main');
    expect(element.querySelector('main#main')).not.toBeNull();
  });

  it('theme toggle switches theme and updates its accessible label', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const button = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      '.theme-toggle',
    )!;

    expect(button.getAttribute('aria-label')).toBe('Switch to dark theme');
    button.click();
    await fixture.whenStable();

    expect(button.getAttribute('aria-label')).toBe('Switch to light theme');
    expect(button.getAttribute('aria-pressed')).toBe('true');
  });
});
