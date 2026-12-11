import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  server: {
    // Dev only: the WebAPI (backend/src/WebAPI) listens on 5278; same-origin keeps the
    // SameSite=Strict refresh cookie working.
    proxy: {
      '/api': 'http://localhost:5278',
    },
  },
  test: {
    environment: 'jsdom',
    // Determinism (docs/testing.md): fixed time zone; setup.ts asserts it took effect.
    env: { TZ: 'Europe/Istanbul' },
    setupFiles: ['./src/test/setup.ts'],
    include: ['src/**/*.test.{ts,tsx}'],
    css: false,
    restoreMocks: true,
  },
});
