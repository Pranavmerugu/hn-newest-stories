/**
 * In-memory Web Storage for tests. Node ≥ 25 defines its own global `localStorage` (undefined unless
 * started with --localstorage-file) that shadows jsdom's, so tests install this instead to stay
 * independent of the Node version.
 */
export class MemoryStorage implements Storage {
  private readonly data = new Map<string, string>();

  get length(): number {
    return this.data.size;
  }

  clear(): void {
    this.data.clear();
  }

  getItem(key: string): string | null {
    return this.data.get(key) ?? null;
  }

  key(index: number): string | null {
    return [...this.data.keys()][index] ?? null;
  }

  removeItem(key: string): void {
    this.data.delete(key);
  }

  setItem(key: string, value: string): void {
    this.data.set(key, String(value));
  }
}

/** Stubs `localStorage` and `matchMedia` on the test window. Undo with `vi.unstubAllGlobals()`. */
export function installBrowserStubs(options: { prefersDark?: () => boolean } = {}): MemoryStorage {
  const storage = new MemoryStorage();
  vi.stubGlobal('localStorage', storage);
  vi.stubGlobal('matchMedia', (query: string) => ({
    matches: options.prefersDark?.() ?? false,
    media: query,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
  }));
  return storage;
}
