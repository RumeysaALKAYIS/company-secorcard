// jsdom has no layout engine and no window.matchMedia: this stub answers width queries from a
// test-controlled viewport width and always reports prefers-reduced-motion (motion off).

const DEFAULT_WIDTH = 1280;
let viewportWidth = DEFAULT_WIDTH;

function evaluate(query: string): boolean {
  if (query.includes('prefers-reduced-motion: reduce')) return true;
  const max = /\(max-width:\s*(\d+)px\)/.exec(query);
  if (max?.[1] !== undefined) return viewportWidth <= Number(max[1]);
  const min = /\(min-width:\s*(\d+)px\)/.exec(query);
  if (min?.[1] !== undefined) return viewportWidth >= Number(min[1]);
  return false;
}

/** Set before rendering: e.g. 390 for a phone. */
export function setViewportWidth(width: number): void {
  viewportWidth = width;
}

export function resetViewport(): void {
  viewportWidth = DEFAULT_WIDTH;
}

export function installMatchMedia(): void {
  Object.defineProperty(window, 'matchMedia', {
    configurable: true,
    writable: true,
    // Deprecated addListener/removeListener are left out on purpose (the app does not use them).
    value: (query: string) =>
      ({
        matches: evaluate(query),
        media: query,
        onchange: null,
        addEventListener: () => undefined,
        removeEventListener: () => undefined,
        dispatchEvent: () => false,
      }) as unknown as MediaQueryList,
  });
}
