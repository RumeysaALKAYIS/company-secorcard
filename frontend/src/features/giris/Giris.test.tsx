import { screen } from '@testing-library/react';
import { HttpResponse, http } from 'msw/http';
import { describe, expect, it } from 'vitest';
import type { LoginRequest } from '../../api/types';
import { deferred, problem, server, tokenResponse } from '../../test/msw';
import { renderApp } from '../../test/renderApp';

const EMAIL = 'ayse@demo-a.test';
const PASSWORD = 'Parola123!';

async function openLogin() {
  const view = renderApp('/giris');
  await screen.findByRole('heading', { name: 'Giriş yap' });
  return view;
}

function submitButton(): HTMLButtonElement {
  return screen.getByRole('button', { name: /Giriş yap/ });
}

describe('Giriş (AC-1, AC-2, AC-3)', () => {
  it("başarılı girişte Karne'ye gider", async () => {
    const gate = deferred();
    const bodies: LoginRequest[] = [];
    server.use(
      http.post('/api/auth/login', async ({ request }) => {
        bodies.push((await request.json()) as LoginRequest);
        await gate.promise;
        return HttpResponse.json(tokenResponse('erisim'));
      }),
    );
    const { user } = await openLogin();

    await user.type(screen.getByLabelText('E-posta'), `  ${EMAIL} `);
    await user.type(screen.getByLabelText('Parola'), PASSWORD);
    await user.click(submitButton());

    // Busy state while the request is pending.
    const busy = await screen.findByRole('button', { name: 'Giriş yapılıyor…' });
    expect((busy as HTMLButtonElement).disabled).toBe(true);

    gate.resolve();

    expect(await screen.findByRole('heading', { name: 'Çeyreğin durumu' })).toBeTruthy();
    expect(await screen.findByText('Karne — 2026 Q4')).toBeTruthy();
    expect(bodies).toEqual([{ email: EMAIL, password: PASSWORD }]);
  });

  it('hatalı giriş mesajı', async () => {
    server.use(http.post('/api/auth/login', () => problem(401, { title: 'Unauthorized' })));
    const { user } = await openLogin();

    await user.type(screen.getByLabelText('E-posta'), 'yok@demo-a.test');
    await user.type(screen.getByLabelText('Parola'), 'yanlis');
    await user.click(submitButton());

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toBe('E-posta veya parola hatalı.');
    expect(submitButton().disabled).toBe(false);
    expect(screen.queryByRole('heading', { name: 'Çeyreğin durumu' })).toBeNull();
  });

  it('kilitli', async () => {
    server.use(http.post('/api/auth/login', () => problem(429, { title: 'Too Many Requests' })));
    const { user } = await openLogin();

    await user.type(screen.getByLabelText('E-posta'), EMAIL);
    await user.type(screen.getByLabelText('Parola'), PASSWORD);
    await user.click(submitButton());

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toBe('Çok fazla başarısız deneme. Lütfen 15 dakika sonra tekrar deneyin.');
    expect(submitButton().disabled).toBe(true);
  });

  it('klavyeyle: e-posta → parola → Giriş yap', async () => {
    const { user } = await openLogin();

    await user.tab();
    expect(document.activeElement).toBe(screen.getByLabelText('E-posta'));
    await user.tab();
    expect(document.activeElement).toBe(screen.getByLabelText('Parola'));
    await user.tab();
    expect(document.activeElement).toBe(submitButton());
  });
});
