import { screen, within } from '@testing-library/react';
import { HttpResponse, http } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { resetSessionForTests } from '../auth/session';
import { setViewportWidth } from '../test/matchMedia';
import { me, problem, server } from '../test/msw';
import { renderApp } from '../test/renderApp';

function openKarneAt(width: number) {
  setViewportWidth(width);
  resetSessionForTests('erisim');
  return renderApp('/karne');
}

describe('AppShell (AC-9)', () => {
  it('≤640 px menü düğmesi', async () => {
    const { user } = openKarneAt(390);
    await screen.findByText('Karne — 2026 Q4');

    // Menu hidden behind the button.
    const menuButton = screen.getByRole('button', { name: 'Menüyü aç' });
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
    expect(screen.queryByRole('navigation', { name: 'Ana menü' })).toBeNull();

    // Opens: navigation, user and "Çıkış" are in the overlay.
    await user.click(menuButton);
    expect(menuButton.getAttribute('aria-expanded')).toBe('true');
    const menu = document.getElementById(menuButton.getAttribute('aria-controls') ?? '');
    expect(menu).not.toBeNull();
    const nav = within(menu as HTMLElement).getByRole('navigation', { name: 'Ana menü' });
    expect(within(nav).getByRole('link', { name: 'Karne' })).toBeTruthy();
    expect(within(menu as HTMLElement).getByText('Ayşe Yılmaz')).toBeTruthy();
    expect(within(menu as HTMLElement).getByRole('button', { name: 'Çıkış' })).toBeTruthy();

    // Closes with the close button; focus returns to the menu button.
    await user.click(screen.getByRole('button', { name: 'Menüyü kapat' }));
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
    expect(screen.queryByRole('navigation', { name: 'Ana menü' })).toBeNull();
    expect(document.activeElement).toBe(menuButton);

    // And with Escape.
    await user.click(menuButton);
    await user.keyboard('{Escape}');
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
  });

  it('≤640 px menüden çıkış başarısız → uyarı menüde görünür, Giriş\'e gidilmez', async () => {
    server.use(http.post('/api/auth/logout', () => problem(503, { correlationId: '0193f7c2-telefon' })));
    const { user } = openKarneAt(390);
    await screen.findByText('Karne — 2026 Q4');

    await user.click(screen.getByRole('button', { name: 'Menüyü aç' }));
    const menu = document.getElementById('mobile-menu') as HTMLElement;
    await user.click(within(menu).getByRole('button', { name: 'Çıkış' }));

    const alert = await within(menu).findByRole('alert');
    expect(alert.textContent).toBe('Çıkış tamamlanamadı. Lütfen tekrar deneyin. Destek kodu: 0193f7c2-telefon');
    expect(screen.getAllByRole('alert')).toHaveLength(1);
    expect(screen.queryByRole('heading', { name: 'Giriş yap' })).toBeNull();
  });

  it('geniş ekranda yan menü görünür, menü düğmesi yok', async () => {
    openKarneAt(1280);
    await screen.findByText('Karne — 2026 Q4');

    expect(screen.getByRole('navigation', { name: 'Ana menü' })).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Menüyü aç' })).toBeNull();
  });
});

/** /api/me fails first with a correlation id, then answers; returns the call counter. */
function meFailsOnce(): () => number {
  let calls = 0;
  server.use(
    http.get('/api/me', () => {
      calls += 1;
      return calls === 1
        ? problem(500, { title: 'Beklenmeyen hata', correlationId: '0193f7c2-me-hata' })
        : HttpResponse.json(me);
    }),
  );
  return () => calls;
}

describe('AppShell — /api/me hatası (L-4)', () => {
  for (const [layout, width] of [
    ['masaüstü üst çubuk', 1280],
    ['telefon başlığı', 390],
  ] as const) {
    it(`${layout}: "Kullanıcı bilgisi yüklenemedi" + Tekrar dene; Karne kartları yine görünür`, async () => {
      const meCalls = meFailsOnce();
      const { user } = openKarneAt(width);

      const banner = screen.getByRole('banner');
      const alert = await within(banner).findByRole('alert');
      expect(alert.textContent).toBe('Kullanıcı bilgisi yüklenemedi · Destek kodu: 0193f7c2-me-hata');
      expect(await screen.findByRole('region', { name: 'Q4 HEDEFİ → GERÇEKLEŞEN' })).toBeTruthy();
      expect(within(banner).queryByText('Ayşe Yılmaz')).toBeNull();

      await user.click(within(banner).getByRole('button', { name: 'Tekrar dene' }));

      expect(await within(banner).findByText('Karne — 2026 Q4')).toBeTruthy();
      expect(within(banner).queryByText('Kullanıcı bilgisi yüklenemedi', { exact: false })).toBeNull();
      expect(meCalls()).toBe(2);
      if (width === 390) {
        await user.click(screen.getByRole('button', { name: 'Menüyü aç' }));
        const menu = document.getElementById('mobile-menu') as HTMLElement;
        expect(within(menu).getByText('Ayşe Yılmaz')).toBeTruthy();
        expect(within(menu).getByText('Sahip · Demo Kurum A')).toBeTruthy();
      } else {
        expect(within(banner).getByText('Ayşe Yılmaz')).toBeTruthy();
        expect(within(banner).getByText('Sahip · Demo Kurum A')).toBeTruthy();
      }
    });
  }

  it('/api/me 401 ve yenilenemiyor → Giriş, "Oturumunuzun süresi doldu"', async () => {
    // Default refresh handler answers 401: the session cannot be renewed.
    server.use(http.get('/api/me', () => problem(401)));
    openKarneAt(1280);

    expect(await screen.findByText(/Oturumunuzun süresi doldu/)).toBeTruthy();
    expect(screen.getByRole('heading', { name: 'Giriş yap' })).toBeTruthy();
    expect(screen.queryByText('Kullanıcı bilgisi yüklenemedi', { exact: false })).toBeNull();
  });
});
