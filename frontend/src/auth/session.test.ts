import { HttpResponse, http } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { me, problem, server, tokenResponse } from '../test/msw';
import { SessionExpiredError, resetSessionForTests, session } from './session';

/** /api/me answers only for the given token; anything else is 401 (expired access token). */
function meFor(validToken: string) {
  return http.get('/api/me', ({ request }) =>
    request.headers.get('Authorization') === `Bearer ${validToken}` ? HttpResponse.json(me) : problem(401),
  );
}

describe('session (AC-4)', () => {
  it("401'de sessiz yenileme; başarısızsa oturum doldu", async () => {
    resetSessionForTests('eski-erisim');
    let refreshCalls = 0;
    server.use(
      meFor('yeni-erisim'),
      http.post('/api/auth/refresh', () => {
        refreshCalls += 1;
        return HttpResponse.json(tokenResponse('yeni-erisim'));
      }),
    );

    // Expired access token: refreshed once, the request is retried, the caller never notices.
    await expect(session.getJson('/api/me')).resolves.toEqual(me);
    expect(refreshCalls).toBe(1);
    expect(session.getSnapshot()).toEqual({ status: 'authenticated', expired: false });

    // Refresh token rejected (expired / revoked / reused): the session ends as "expired".
    server.use(
      meFor('hicbiri'),
      http.post('/api/auth/refresh', () => {
        refreshCalls += 1;
        return problem(401);
      }),
    );
    await expect(session.getJson('/api/me')).rejects.toBeInstanceOf(SessionExpiredError);
    expect(refreshCalls).toBe(2);
    expect(session.getSnapshot()).toEqual({ status: 'anonymous', expired: true });
  });

  it('eşzamanlı 401 yanıtları tek bir yenileme isteği yapar', async () => {
    resetSessionForTests('eski-erisim');
    let refreshCalls = 0;
    server.use(
      meFor('yeni-erisim'),
      http.post('/api/auth/refresh', () => {
        refreshCalls += 1;
        return HttpResponse.json(tokenResponse('yeni-erisim'));
      }),
    );

    const results = await Promise.all([session.getJson('/api/me'), session.getJson('/api/me')]);

    expect(results).toEqual([me, me]);
    expect(refreshCalls).toBe(1);
  });

  it('erişim anahtarı tarayıcı deposuna yazılmaz', async () => {
    server.use(http.post('/api/auth/login', () => HttpResponse.json(tokenResponse('gizli-erisim'))));

    await expect(session.login({ email: 'ayse@demo-a.test', password: 'Parola123!' })).resolves.toEqual({
      kind: 'ok',
    });

    expect(window.localStorage.length).toBe(0);
    expect(window.sessionStorage.length).toBe(0);
    expect(document.cookie).not.toContain('gizli-erisim');
  });

  it('açılışta geçerli yenileme çereziyle oturum sessizce geri gelir', async () => {
    server.use(http.post('/api/auth/refresh', () => HttpResponse.json(tokenResponse('cerezden'))));

    await session.bootstrap();

    expect(session.getSnapshot()).toEqual({ status: 'authenticated', expired: false });
  });
});
