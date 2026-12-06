import { HttpResponse, http } from 'msw/http';
import { describe, expect, it, vi } from 'vitest';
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

/** A LockManager test double that really serializes callbacks per lock name (FIFO). */
function installFakeLocks(): { requested: string[]; uninstall: () => void } {
  const tails = new Map<string, Promise<unknown>>();
  const requested: string[] = [];
  const locks = {
    request: (name: string, callback: () => Promise<unknown>): Promise<unknown> => {
      requested.push(name);
      const run = (tails.get(name) ?? Promise.resolve()).then(() => callback());
      tails.set(
        name,
        run.catch(() => undefined),
      );
      return run;
    },
  };
  Object.defineProperty(window.navigator, 'locks', { configurable: true, value: locks });
  return {
    requested,
    uninstall: () => {
      Reflect.deleteProperty(window.navigator, 'locks');
    },
  };
}

/**
 * The server side of refresh rotation: the browser presents the cookie current at send time; if it
 * was rotated meanwhile the server sees reuse and answers 401 (spec 0001, R4).
 */
function rotatingRefreshServer(): { maxConcurrent: () => number; outcomes: string[] } {
  let cookie = 1;
  let active = 0;
  let maxActive = 0;
  const outcomes: string[] = [];
  server.use(
    http.post('/api/auth/refresh', async () => {
      const presented = cookie;
      active += 1;
      maxActive = Math.max(maxActive, active);
      await new Promise((resolve) => setTimeout(resolve, 20));
      active -= 1;
      if (presented !== cookie) {
        outcomes.push('reuse');
        return problem(401);
      }
      cookie += 1;
      outcomes.push('rotated');
      return HttpResponse.json(tokenResponse(`erisim-${cookie}`));
    }),
  );
  return { maxConcurrent: () => maxActive, outcomes };
}

/** A fresh copy of the session module: what a second browser tab has. */
async function openTab(): Promise<typeof session> {
  vi.resetModules();
  return (await import('./session')).session;
}

describe('session — sekmeler arası yenileme (M-2)', () => {
  it('iki sekme açılışta yenileme isteklerini üst üste göndermez', async () => {
    const fake = installFakeLocks();
    try {
      const refresh = rotatingRefreshServer();
      const tabA = await openTab();
      const tabB = await openTab();

      await Promise.all([tabA.bootstrap(), tabB.bootstrap()]);

      expect(refresh.maxConcurrent()).toBe(1);
      expect(refresh.outcomes).toEqual(['rotated', 'rotated']);
      expect(tabA.getSnapshot()).toEqual({ status: 'authenticated', expired: false });
      expect(tabB.getSnapshot()).toEqual({ status: 'authenticated', expired: false });
      expect(fake.requested).toEqual(['secorcard-refresh', 'secorcard-refresh']);
    } finally {
      fake.uninstall();
    }
  });

  it('kilit varken sekme içi eşzamanlı 401 yanıtları tek kilit ve tek yenileme kullanır', async () => {
    const fake = installFakeLocks();
    try {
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
      expect(fake.requested).toEqual(['secorcard-refresh']);
    } finally {
      fake.uninstall();
    }
  });

  it('Web Locks yoksa sekme içi tekilleştirme aynen sürer', async () => {
    expect('locks' in window.navigator).toBe(false);
    let refreshCalls = 0;
    server.use(
      meFor('cerezden'),
      http.post('/api/auth/refresh', () => {
        refreshCalls += 1;
        return HttpResponse.json(tokenResponse('cerezden'));
      }),
    );

    await Promise.all([session.bootstrap(), session.bootstrap(), session.getJson('/api/me')]);

    expect(refreshCalls).toBe(1);
    expect(session.getSnapshot()).toEqual({ status: 'authenticated', expired: false });
  });
});

describe('session — kilit tutan yenilemenin zaman aşımı (N-5)', () => {
  it('yanıt vermeyen yenileme 15 sn sonra iptal edilir: oturum doldu, kilidi bekleyen sekme ilerler', async () => {
    const fake = installFakeLocks();
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    try {
      let refreshCalls = 0;
      let firstAborted = false;
      server.use(
        http.post('/api/auth/refresh', ({ request }) => {
          refreshCalls += 1;
          if (refreshCalls > 1) return HttpResponse.json(tokenResponse('b-erisim'));
          // The first refresh never answers (dead network); only the client can give up on it.
          request.signal.addEventListener('abort', () => {
            firstAborted = true;
          });
          return new Promise<never>(() => undefined);
        }),
        http.get('/api/me', () => problem(401)),
      );
      const tabA = await openTab();
      const tabB = await openTab();

      // A's request needs a refresh; B starts up while A's refresh holds the lock.
      const requestA = tabA.getJson('/api/me').then(
        () => 'resolved',
        (error: unknown) => error,
      );
      await vi.advanceTimersByTimeAsync(0);
      const startB = tabB.bootstrap();

      await vi.advanceTimersByTimeAsync(14_999);
      expect(refreshCalls).toBe(1);
      expect(tabA.getSnapshot()).toEqual({ status: 'unknown', expired: false });
      expect(tabB.getSnapshot()).toEqual({ status: 'unknown', expired: false });

      expect(firstAborted).toBe(false);

      await vi.advanceTimersByTimeAsync(1);
      // tabA is its own module copy, so its SessionExpiredError is a different class: match by name.
      await expect(requestA).resolves.toMatchObject({ name: 'SessionExpiredError' });
      expect(firstAborted).toBe(true);
      expect(tabA.getSnapshot()).toEqual({ status: 'anonymous', expired: true });

      await startB;
      expect(refreshCalls).toBe(2);
      expect(tabB.getSnapshot()).toEqual({ status: 'authenticated', expired: false });
      expect(fake.requested).toEqual(['secorcard-refresh', 'secorcard-refresh']);
    } finally {
      vi.useRealTimers();
      fake.uninstall();
    }
  });
});
