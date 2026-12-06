import { TestBed } from '@angular/core/testing';
import { installBrowserStubs, MemoryStorage } from '../../../testing/memory-storage';
import { STORAGE_KEYS } from '../constants/app.constants';
import { ThemeService } from './theme.service';

describe('ThemeService', () => {
  let systemDark: boolean;
  let storage: MemoryStorage;

  beforeEach(() => {
    systemDark = false;
    storage = installBrowserStubs({ prefersDark: () => systemDark });
  });

  afterEach(() => vi.unstubAllGlobals());

  function create(): ThemeService {
    const service = TestBed.inject(ThemeService);
    TestBed.tick(); // flush the effect that writes data-theme
    return service;
  }

  it('follows the system preference by default', () => {
    systemDark = true;

    const service = create();

    expect(service.preference()).toBe('system');
    expect(service.theme()).toBe('dark');
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
  });

  it('toggle overrides the system preference and persists the choice', () => {
    const service = create();

    service.toggle();
    TestBed.tick();

    expect(service.theme()).toBe('dark');
    expect(storage.getItem(STORAGE_KEYS.theme)).toBe('dark');
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
  });

  it('restores a stored choice', () => {
    systemDark = true;
    storage.setItem(STORAGE_KEYS.theme, 'light');

    expect(create().theme()).toBe('light');
  });

  it('ignores invalid stored values', () => {
    storage.setItem(STORAGE_KEYS.theme, 'purple');

    expect(create().preference()).toBe('system');
  });

  it('keeps working when storage throws', () => {
    vi.spyOn(storage, 'getItem').mockImplementation(() => {
      throw new Error('SecurityError');
    });
    vi.spyOn(storage, 'setItem').mockImplementation(() => {
      throw new Error('QuotaExceededError');
    });

    const service = create();
    service.toggle();

    expect(service.theme()).toBe('dark');
  });
});
