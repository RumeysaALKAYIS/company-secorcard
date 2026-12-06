import { screen } from '@testing-library/react';
import { HttpResponse, http } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { problem, server, tokenResponse } from '../test/msw';
import { renderApp } from '../test/renderApp';
import { resetSessionForTests } from './session';

describe('ProtectedRoute (AC-6, AC-4, AC-5)', () => {
  it("oturumsuz Karne adresi Giriş'e yönlendirir", async () => {
    renderApp('/karne');

    expect(await screen.findByRole('heading', { name: 'Giriş yap' })).toBeTruthy();
    expect(screen.queryByRole('heading', { name: 'Çeyreğin durumu' })).toBeNull();
    // A plain redirect is not an expired session.
    expect(screen.queryByText(/Oturumunuzun süresi doldu/)).toBeNull();
  });

  it("bilinmeyen adres oturumsuzken Giriş'e varır", async () => {
    renderApp('/');

    expect(await screen.findByRole('heading', { name: 'Giriş yap' })).toBeTruthy();
  });

  it("oturumu olan kullanıcı Giriş'e gidince Karne'ye yönlendirilir", async () => {
    resetSessionForTests('erisim');
    renderApp('/giris');

    expect(await screen.findByRole('heading', { name: 'Çeyreğin durumu' })).toBeTruthy();
    expect(screen.queryByRole('heading', { name: 'Giriş yap' })).toBeNull();
  });

  it('geçerli yenileme çereziyle açılışta doğrudan Karne açılır', async () => {
    server.use(http.post('/api/auth/refresh', () => HttpResponse.json(tokenResponse('cerezden'))));
    renderApp('/karne');

    expect(await screen.findByRole('heading', { name: 'Çeyreğin durumu' })).toBeTruthy();
  });

  it("yenilenemeyen oturum Giriş'i 'oturum doldu' mesajıyla açar", async () => {
    resetSessionForTests('suresi-dolmus');
    server.use(
      http.get('/api/me', () => problem(401)),
      http.get('/api/scorecard/summary', () => problem(401)),
      http.post('/api/auth/refresh', () => problem(401)),
    );
    renderApp('/karne');

    expect(await screen.findByRole('heading', { name: 'Giriş yap' })).toBeTruthy();
    expect(screen.getByRole('status').textContent).toBe('Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.');
  });
});
