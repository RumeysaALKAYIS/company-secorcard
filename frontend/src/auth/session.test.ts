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

interface TrackedCall {
  kind: 'refresh' | 'logout';
  /** The refresh cookie the browser presented at send time (0 = cleared). */
  presented: number;
  start: number;
  end: number;
}

/**
 * Refresh rotation plus logout on one server: every request records the cookie presented at send
 * time and the [start, end] interval it was in flight, so a test can prove that a refresh and a
 * logout never overlapped (review 2, N-2).
 */
function rotatingServerWithLogout(): { calls: TrackedCall[] } {
  let cookie = 1;
  let clock = 0;
  const calls: TrackedCall[] = [];
  const track = async (kind: TrackedCall['kind']): Promise<TrackedCall> => {
    clock += 1;
    const call: TrackedCall = { kind, presented: cookie, start: clock, end: 0 };
    calls.push(call);
    await new Promise((resolve) => setTimeout(resolve, 20));
    clock += 1;
    call.end = clock;
    return call;
  };
  server.use(
    http.post('/api/auth/refresh', async () => {
      const call = await track('refresh');
      if (call.presented === 0 || call.presented !== cookie) return problem(401);
      cookie += 1;
      return HttpResponse.json(tokenResponse(`erisim-${cookie}`));
    }),
    http.post('/api/auth/logout', async () => {
      await track('logout');
      cookie = 0; // the server revokes the chain and clears the cookie
      return new HttpResponse(null, { status: 204 });
    }),
  );
  return { calls };
}

/** Resolves to 'stuck' if the promise has not settled within ms (a deadlock shows as 'stuck'). */
function settleWithin<T>(promise: Promise<T>, ms: number): Promise<T | 'stuck'> {
  const stuck = new Promise<'stuck'>((resolve) => {
    setTimeout(() => {
      resolve('stuck');
    }, ms);
  });
  return Promise.race([promise, stuck]);
}

/** Logout answers 204 only for the renewed access token; the old one gets 401. */
function logoutNeedsRenewedToken(): { refreshCalls: () => number; logoutAuth: (string | null)[] } {
  let refreshCalls = 0;
  const logoutAuth: (string | null)[] = [];
  server.use(
    http.post('/api/auth/refresh', () => {
      refreshCalls += 1;
      return HttpResponse.json(tokenResponse('yeni-erisim'));
    }),
    http.post('/api/auth/logout', ({ request }) => {
      const auth = request.headers.get('Authorization');
      logoutAuth.push(auth);
      return auth === 'Bearer yeni-erisim' ? new HttpResponse(null, { status: 204 }) : problem(401);
    }),
  );
  return { refreshCalls: () => refreshCalls, logoutAuth };
}

describe('session — çıkış ve sekmeler arası kilit (N-2)', () => {
  it('B sekmesindeki yenileme ile A sekmesindeki çıkış üst üste binmez; çıkış döndürülmüş çerezi gönderir', async () => {
    const fake = installFakeLocks();
    try {
      const { calls } = rotatingServerWithLogout();
      const tabA = await openTab();
      const tabB = await openTab();

      // B starts its refresh first; A clicks "Çıkış" while B's request is still in flight.
      const refreshB = tabB.bootstrap();
      const logoutA = tabA.logout();
      await refreshB;

      await expect(logoutA).resolves.toEqual({ kind: 'ok' });
      expect(calls.map((c) => c.kind)).toEqual(['refresh', 'logout']);
      const [refresh, logout] = calls as [TrackedCall, TrackedCall];
      // No overlap: the logout left only after the refresh answered.
      expect(logout.start).toBeGreaterThan(refresh.end);
      // B's rotation replaced cookie 1 with 2 before A's logout was sent: the server revokes 2.
      expect(logout.presented).toBe(2);
      expect(fake.requested).toEqual(['secorcard-refresh', 'secorcard-refresh']);
    } finally {
      fake.uninstall();
    }
  });

  it('çıkış içindeki 401 → yenileme → yeniden deneme yolu kilitte kilitlenmez', async () => {
    const fake = installFakeLocks();
    try {
      resetSessionForTests('eski-erisim');
      const server401 = logoutNeedsRenewedToken();

      await expect(settleWithin(session.logout(), 1000)).resolves.toEqual({ kind: 'ok' });

      expect(server401.refreshCalls()).toBe(1);
      expect(server401.logoutAuth).toEqual(['Bearer eski-erisim', 'Bearer yeni-erisim']);
      // One lock for the whole logout: the refresh inside it runs under the lock already held.
      expect(fake.requested).toEqual(['secorcard-refresh']);
      expect(session.getSnapshot()).toEqual({ status: 'anonymous', expired: false });
    } finally {
      fake.uninstall();
    }
  });

  it('Web Locks yoksa çıkış 401 → yenileme → yeniden deneme ile aynen sürer', async () => {
    expect('locks' in window.navigator).toBe(false);
    resetSessionForTests('eski-erisim');
    const server401 = logoutNeedsRenewedToken();

    await expect(session.logout()).resolves.toEqual({ kind: 'ok' });

    expect(server401.refreshCalls()).toBe(1);
    expect(server401.logoutAuth).toEqual(['Bearer eski-erisim', 'Bearer yeni-erisim']);
    expect(session.getSnapshot()).toEqual({ status: 'anonymous', expired: false });
  });

  it('kilit içinde çıkış başarısızsa (503) oturum sürer ve kilit bırakılır', async () => {
    const fake = installFakeLocks();
    try {
      resetSessionForTests('erisim');
      server.use(
        http.post('/api/auth/logout', () => problem(503, { correlationId: 'kor-1' })),
        http.post('/api/auth/refresh', () => HttpResponse.json(tokenResponse('b-erisim'))),
      );

      await expect(session.logout()).resolves.toEqual({ kind: 'failed', correlationId: 'kor-1' });
      expect(session.getSnapshot()).toEqual({ status: 'authenticated', expired: false });
      expect(fake.requested).toEqual(['secorcard-refresh']);

      // The lock was released: a refresh in another tab still gets it.
      const tabB = await openTab();
      await expect(settleWithin(tabB.bootstrap(), 1000)).resolves.toBeUndefined();
      expect(tabB.getSnapshot()).toEqual({ status: 'authenticated', expired: false });
    } finally {
      fake.uninstall();
    }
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

describe('session — kilit tutan çıkışın zaman aşımı (review 3, R3-1)', () => {
  it('yanıt vermeyen çıkış 15 sn sonra başarısız sayılır: oturum sürer, kilit bırakılır', async () => {
    const fake = installFakeLocks();
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    try {
      resetSessionForTests('erisim');
      let logoutAborted = false;
      server.use(
        http.post('/api/auth/logout', ({ request }) => {
          // Dead network: only the client can give up on this request.
          request.signal.addEventListener('abort', () => {
            logoutAborted = true;
          });
          return new Promise<never>(() => undefined);
        }),
        http.post('/api/auth/refresh', () => HttpResponse.json(tokenResponse('b-erisim'))),
      );

      const result = session.logout();
      await vi.advanceTimersByTimeAsync(14_999);
      expect(logoutAborted).toBe(false);
      expect(session.getSnapshot()).toEqual({ status: 'authenticated', expired: false });

      await vi.advanceTimersByTimeAsync(1);
      await expect(result).resolves.toEqual({ kind: 'failed', correlationId: undefined });
      expect(logoutAborted).toBe(true);
      expect(session.getSnapshot()).toEqual({ status: 'authenticated', expired: false });

      // The lock was released: another tab's startup refresh still gets it.
      const tabB = await openTab();
      await tabB.bootstrap();
      expect(tabB.getSnapshot()).toEqual({ status: 'authenticated', expired: false });
      expect(fake.requested).toEqual(['secorcard-refresh', 'secorcard-refresh']);
    } finally {
      vi.useRealTimers();
      fake.uninstall();
    }
  });
});
