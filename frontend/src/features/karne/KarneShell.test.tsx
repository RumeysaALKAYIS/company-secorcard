import { screen, within } from '@testing-library/react';
import { HttpResponse, http } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { resetSessionForTests } from '../../auth/session';
import { deferred, emptySummary, problem, server } from '../../test/msw';
import { renderApp } from '../../test/renderApp';

const heroCards = [
  ['Q4 HEDEFİ → GERÇEKLEŞEN', 'Henüz hedef girilmedi'],
  ['AÇIK TEKLİF HATTI', 'Henüz teklif yok'],
  ['BU AY GELİR − GİDER', 'Henüz gelir veya gider yok'],
  ['GECİKEN TAHSİLAT', 'Geciken tahsilat yok'],
] as const;

function openKarne() {
  resetSessionForTests('erisim');
  return renderApp('/karne');
}

describe('Karne kabuğu (AC-1, AC-5, AC-7, AC-8)', () => {
  it('üst çubukta ad, rol, kurum, 2026 Q4', async () => {
    openKarne();

    const banner = screen.getByRole('banner');
    expect(await within(banner).findByText('Ayşe Yılmaz')).toBeTruthy();
    expect(within(banner).getByText('Sahip · Demo Kurum A')).toBeTruthy();
    expect(within(banner).getByText('Karne — 2026 Q4')).toBeTruthy();
    expect(within(banner).getByRole('button', { name: 'Çıkış' })).toBeTruthy();
  });

  it('boş durum: 4 kart, grafik boş, 4 yakında öğesi', async () => {
    openKarne();

    expect(await screen.findByRole('region', { name: heroCards[0][0] })).toBeTruthy();
    expect(document.querySelector('.page-subtitle')?.textContent).toBe('2026 Q4 · Tüm tutarlar KDV hariç · Henüz veri yok');
    for (const [title, emptyText] of heroCards) {
      const card = screen.getByRole('region', { name: title });
      // Decorative (VERIFY 1, V-3): the empty text carries the meaning.
      expect(within(card).getByText('—').getAttribute('aria-hidden')).toBe('true');
      expect(within(card).getByText(emptyText)).toBeTruthy();
    }

    const chart = screen.getByRole('region', { name: 'AYLIK HEDEF VS GERÇEKLEŞME — SON 6 AY' });
    expect(within(chart).getByText('Karne henüz boş')).toBeTruthy();

    const nav = screen.getByRole('navigation', { name: 'Ana menü' });
    const karne = within(nav).getByRole('link', { name: 'Karne' });
    expect(karne.getAttribute('aria-current')).toBe('page');
    const upcoming = within(nav).getAllByRole('link', { name: /yakında/ });
    expect(upcoming.map((link) => link.textContent)).toEqual([
      'Teklif Hattı yakında',
      'İşler ve Gelir yakında',
      'Giderler yakında',
      'Hedefler yakında',
    ]);
    for (const link of upcoming) {
      expect(link.getAttribute('aria-disabled')).toBe('true');
      expect(link.hasAttribute('href')).toBe(false);
    }
  });

  it('yükleniyor', async () => {
    const gate = deferred();
    server.use(
      http.get('/api/scorecard/summary', async () => {
        await gate.promise;
        return HttpResponse.json(emptySummary);
      }),
    );
    openKarne();

    const status = await screen.findByRole('status');
    expect(status.textContent).toBe('Karne yükleniyor');
    expect(screen.queryByRole('region', { name: heroCards[0][0] })).toBeNull();

    gate.resolve();

    expect(await screen.findByRole('region', { name: heroCards[0][0] })).toBeTruthy();
    expect(screen.queryByRole('status')).toBeNull();
  });

  it('hata + korelasyon + tekrar dene', async () => {
    let calls = 0;
    server.use(
      http.get('/api/scorecard/summary', () => {
        calls += 1;
        return calls === 1
          ? problem(500, { title: 'Beklenmeyen hata', correlationId: '0193f7c2-karne-hata' })
          : HttpResponse.json(emptySummary);
      }),
    );
    const { user } = openKarne();

    const alert = await screen.findByRole('alert');
    expect(within(alert).getByRole('heading', { name: 'Karne yüklenemedi' })).toBeTruthy();
    expect(alert.textContent).toContain(
      'Beklenmeyen bir hata oluştu. Sorun sürerse bu kodu destekle paylaşın: 0193f7c2-karne-hata',
    );

    await user.click(within(alert).getByRole('button', { name: 'Tekrar dene' }));

    expect(await screen.findByRole('region', { name: heroCards[0][0] })).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
    expect(calls).toBe(2);
  });

  it('Çıkış → Giriş', async () => {
    let logoutCalls = 0;
    server.use(
      http.post('/api/auth/logout', ({ request }) => {
        logoutCalls += 1;
        expect(request.headers.get('Authorization')).toBe('Bearer erisim');
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { user } = openKarne();
    await screen.findByText('Ayşe Yılmaz');

    await user.click(screen.getByRole('button', { name: 'Çıkış' }));

    expect(await screen.findByRole('heading', { name: 'Giriş yap' })).toBeTruthy();
    expect(logoutCalls).toBe(1);
    expect(screen.queryByText(/Oturumunuzun süresi doldu/)).toBeNull();
  });

  it('Çıkış sunucu hatası (500) → Karne\'de kalır, uyarı ve destek kodu; tekrar denenebilir', async () => {
    let logoutCalls = 0;
    const gate = deferred();
    server.use(
      http.post('/api/auth/logout', async () => {
        logoutCalls += 1;
        if (logoutCalls > 1) return new HttpResponse(null, { status: 204 });
        await gate.promise;
        return problem(500, { title: 'Beklenmeyen hata', correlationId: '0193f7c2-cikis-hata' });
      }),
    );
    const { user } = openKarne();
    await screen.findByText('Ayşe Yılmaz');

    await user.click(screen.getByRole('button', { name: 'Çıkış' }));
    // While busy the button is disabled; browsers move focus off a disabled element (jsdom does not).
    expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Çıkış' }).disabled).toBe(true);
    (document.activeElement as HTMLElement).blur();
    gate.resolve();

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toBe('Çıkış tamamlanamadı. Lütfen tekrar deneyin. Destek kodu: 0193f7c2-cikis-hata');
    expect(screen.queryByRole('heading', { name: 'Giriş yap' })).toBeNull();
    expect(screen.getByRole('region', { name: heroCards[0][0] })).toBeTruthy();
    const logout = screen.getByRole<HTMLButtonElement>('button', { name: 'Çıkış' });
    expect(logout.disabled).toBe(false);
    expect(document.activeElement).toBe(logout);

    // "Çıkış" still works: the retry ends the session.
    await user.click(logout);

    expect(await screen.findByRole('heading', { name: 'Giriş yap' })).toBeTruthy();
    expect(logoutCalls).toBe(2);
  });

  it('Çıkış ağ hatası → Karne\'de kalır, uyarı', async () => {
    server.use(http.post('/api/auth/logout', () => HttpResponse.error()));
    const { user } = openKarne();
    await screen.findByText('Ayşe Yılmaz');

    await user.click(screen.getByRole('button', { name: 'Çıkış' }));

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toBe('Çıkış tamamlanamadı. Lütfen tekrar deneyin.');
    expect(screen.queryByRole('heading', { name: 'Giriş yap' })).toBeNull();
    expect(screen.getByRole<HTMLButtonElement>('button', { name: 'Çıkış' }).disabled).toBe(false);
  });

  it('Çıkış 401 (oturum zaten bitmiş) → Giriş', async () => {
    // Access token rejected and no refresh cookie left (default refresh handler answers 401).
    server.use(http.post('/api/auth/logout', () => problem(401)));
    const { user } = openKarne();
    await screen.findByText('Ayşe Yılmaz');

    await user.click(screen.getByRole('button', { name: 'Çıkış' }));

    expect(await screen.findByRole('heading', { name: 'Giriş yap' })).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
  });
});
