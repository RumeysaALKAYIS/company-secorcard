import { cleanup } from '@testing-library/react';
import { afterAll, afterEach, beforeAll } from 'vitest';
import { resetSessionForTests } from '../auth/session';
import { installMatchMedia, resetViewport } from './matchMedia';
import { server } from './msw';

// Determinism (docs/testing.md): time zone from vite.config.ts `test.env`, checked here.
const timeZone = Intl.DateTimeFormat().resolvedOptions().timeZone;
if (timeZone !== 'Europe/Istanbul') {
  throw new Error(`Tests must run with TZ=Europe/Istanbul, got ${timeZone}`);
}

// Motion off: the app's own switch (styles.css) plus prefers-reduced-motion in matchMedia.
document.documentElement.dataset.motion = 'off';
document.documentElement.lang = 'tr';
installMatchMedia();

beforeAll(() => {
  server.listen({ onUnhandledFrame: 'error' });
});

afterEach(() => {
  cleanup();
  server.resetHandlers();
  resetSessionForTests();
  resetViewport();
  window.localStorage.clear();
  window.sessionStorage.clear();
});

afterAll(() => {
  server.close();
});
