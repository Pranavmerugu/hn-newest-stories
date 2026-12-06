import { DOCUMENT } from '@angular/common';
import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { STORAGE_KEYS } from '../constants/app.constants';

export type ThemePreference = 'light' | 'dark' | 'system';
export type Theme = Exclude<ThemePreference, 'system'>;

const DARK_SCHEME_QUERY = '(prefers-color-scheme: dark)';

/**
 * Light/dark theme. Follows the OS until the user picks one; the choice is persisted and applied as
 * <html data-theme="..."> so CSS custom properties can switch palettes.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly window = this.document.defaultView;
  private readonly mediaQuery = this.window?.matchMedia?.(DARK_SCHEME_QUERY);

  private readonly systemPrefersDark = signal(this.mediaQuery?.matches ?? false);
  readonly preference = signal<ThemePreference>(this.readStoredPreference());

  readonly theme = computed<Theme>(() => {
    const preference = this.preference();
    if (preference !== 'system') {
      return preference;
    }
    return this.systemPrefersDark() ? 'dark' : 'light';
  });

  constructor() {
    this.mediaQuery?.addEventListener('change', (event) =>
      this.systemPrefersDark.set(event.matches),
    );

    effect(() => this.document.documentElement.setAttribute('data-theme', this.theme()));
  }

  /** Flips between light and dark; an explicit choice overrides the OS setting from then on. */
  toggle(): void {
    const next: Theme = this.theme() === 'dark' ? 'light' : 'dark';
    this.preference.set(next);

    try {
      this.window?.localStorage?.setItem(STORAGE_KEYS.theme, next);
    } catch {
      // Storage can be unavailable (private browsing, blocked cookies); the choice then lasts for this visit only.
    }
  }

  private readStoredPreference(): ThemePreference {
    try {
      const stored = this.window?.localStorage?.getItem(STORAGE_KEYS.theme);
      return stored === 'light' || stored === 'dark' ? stored : 'system';
    } catch {
      return 'system';
    }
  }
}
