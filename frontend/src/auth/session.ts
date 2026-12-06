import { apiUrl, toApiError } from '../api/http';
import type { LoginRequest, LoginResponse, RefreshResponse } from '../api/types';

/**
 * Session store (spec 0001, R4/R5). The access token lives in memory only — never in
 * localStorage/sessionStorage; the refresh token is an httpOnly cookie the browser sends to
 * /api/auth/refresh by itself.
 */
export type SessionStatus = 'unknown' | 'authenticated' | 'anonymous';

export interface SessionSnapshot {
  status: SessionStatus;
  /** True after a refresh failed: the login screen shows "Oturumunuzun süresi doldu". */
  expired: boolean;
}

export type LoginResult =
  | { kind: 'ok' }
  | { kind: 'invalid' }
  | { kind: 'locked' }
  | { kind: 'failed'; correlationId: string | undefined };

export type LogoutResult = { kind: 'ok' } | { kind: 'failed'; correlationId: string | undefined };

/** Thrown by authorizedFetch when the session could not be renewed. */
export class SessionExpiredError extends Error {
  constructor() {
    super('Session expired');
    this.name = 'SessionExpiredError';
  }
}

const initialSnapshot: SessionSnapshot = { status: 'unknown', expired: false };

let accessToken: string | null = null;
let snapshot: SessionSnapshot = initialSnapshot;
let refreshInFlight: Promise<boolean> | null = null;
let bootstrapInFlight: Promise<void> | null = null;
const listeners = new Set<() => void>();

function setSnapshot(next: SessionSnapshot): void {
  if (next.status === snapshot.status && next.expired === snapshot.expired) return;
  snapshot = next;
  for (const listener of listeners) listener();
}

function readToken(body: unknown): string | null {
  // Login (`LoginResponse`) and refresh (`RefreshResponse`) both carry `accessToken: string`.
  // Login may answer without a token (a second factor is required): that is not a session.
  const value = (body as Partial<LoginResponse | RefreshResponse> | null)?.accessToken;
  return typeof value === 'string' && value.length > 0 ? value : null;
}

function authenticate(token: string): void {
  accessToken = token;
  setSnapshot({ status: 'authenticated', expired: false });
}

function send(path: string, init: RequestInit = {}): Promise<Response> {
  const headers = new Headers(init.headers);
  if (accessToken !== null) headers.set('Authorization', `Bearer ${accessToken}`);
  return fetch(apiUrl(path), { ...init, headers, credentials: 'same-origin' });
}

/**
 * A refresh (or logout, review 3 R3-1) that has not answered by then counts as failed (review 2, N-5): it runs while holding
 * the cross-tab lock, so a hanging network would otherwise block every tab's refresh and startup.
 */
const REFRESH_TIMEOUT_MS = 15_000;

async function doRefresh(): Promise<boolean> {
  const controller = new AbortController();
  const timer = setTimeout(() => {
    controller.abort();
  }, REFRESH_TIMEOUT_MS);
  try {
    const response = await fetch(apiUrl('/api/auth/refresh'), {
      method: 'POST',
      credentials: 'same-origin',
      signal: controller.signal,
    });
    if (!response.ok) return false;
    const token = readToken(await response.json());
    if (token === null) return false;
    authenticate(token);
    return true;
  } catch {
    // Network error, unreadable body or timeout (AbortError): the refresh failed.
    return false;
  } finally {
    clearTimeout(timer);
  }
}

/** Name of the Web Lock that serializes refresh (and logout) across this origin's tabs. */
const REFRESH_LOCK = 'secorcard-refresh';

function lockManager(): LockManager | undefined {
  return 'locks' in navigator ? navigator.locks : undefined;
}

/**
 * One refresh at a time across tabs (review 1, M-2). The refresh cookie rotates on every use and the
 * server revokes the whole chain when a rotated cookie comes back, so two tabs must never send the
 * same cookie: while one tab holds the lock the other waits, and then sends the cookie the first
 * tab's rotation already replaced. Without the Web Locks API (old browsers, jsdom) only the in-tab
 * dedupe of refreshOnce applies.
 */
function refreshAcrossTabs(): Promise<boolean> {
  const locks = lockManager();
  if (locks === undefined) return doRefresh();
  // doRefresh never rejects, so a rejection means the lock itself failed (e.g. SecurityError).
  return locks.request(REFRESH_LOCK, doRefresh).catch(doRefresh);
}

/** One refresh at a time: concurrent 401s share the same request (the cookie rotates). */
function refreshOnce(): Promise<boolean> {
  refreshInFlight ??= refreshAcrossTabs().finally(() => {
    refreshInFlight = null;
  });
  return refreshInFlight;
}

/**
 * One POST /api/auth/logout, aborted after REFRESH_TIMEOUT_MS (review 3, R3-1): logout also holds
 * the cross-tab lock, so a hanging request must not block every tab. Rejects on timeout.
 */
async function sendLogoutOnce(): Promise<Response> {
  const controller = new AbortController();
  const timer = setTimeout(() => {
    controller.abort();
  }, REFRESH_TIMEOUT_MS);
  try {
    return await send('/api/auth/logout', { method: 'POST', signal: controller.signal });
  } finally {
    clearTimeout(timer);
  }
}

/**
 * POST /api/auth/logout; on 401 (expired access token) renews it with `refresh` and retries once.
 * Resolves to null on a network error; never rejects.
 */
async function sendLogout(refresh: () => Promise<boolean>): Promise<Response | null> {
  try {
    let response = await sendLogoutOnce();
    if (response.status === 401 && (await refresh())) {
      response = await sendLogoutOnce();
    }
    return response;
  } catch {
    return null;
  }
}

/**
 * Logout under the same cross-tab lock as refresh (review 2, N-2): it waits for another tab's
 * refresh to finish, so it sends the latest rotated cookie, and no refresh response can set a fresh
 * cookie after the server cleared it. Web Locks are not re-entrant, so the 401 → refresh inside the
 * held lock calls doRefresh directly (requesting the lock again would wait for itself forever).
 * Without the Web Locks API, logout behaves as before (in-tab refreshOnce).
 */
function logoutAcrossTabs(): Promise<Response | null> {
  const locks = lockManager();
  if (locks === undefined) return sendLogout(refreshOnce);
  // sendLogout never rejects, so a rejection means the lock itself failed (e.g. SecurityError).
  return locks.request(REFRESH_LOCK, () => sendLogout(doRefresh)).catch(() => sendLogout(refreshOnce));
}

function expire(): void {
  accessToken = null;
  setSnapshot({ status: 'anonymous', expired: true });
}

export const session = {
  subscribe: (listener: () => void): (() => void) => {
    listeners.add(listener);
    return () => listeners.delete(listener);
  },

  getSnapshot: (): SessionSnapshot => {
    return snapshot;
  },

  /** On app start the memory is empty; a still-valid refresh cookie restores the session silently. */
  bootstrap: (): Promise<void> => {
    if (snapshot.status !== 'unknown') return Promise.resolve();
    bootstrapInFlight ??= refreshOnce().then((ok) => {
      bootstrapInFlight = null;
      if (!ok && snapshot.status === 'unknown') setSnapshot({ status: 'anonymous', expired: false });
    });
    return bootstrapInFlight;
  },

  login: async (request: LoginRequest): Promise<LoginResult> => {
    let response: Response;
    try {
      response = await fetch(apiUrl('/api/auth/login'), {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(request),
        credentials: 'same-origin',
      });
    } catch {
      return { kind: 'failed', correlationId: undefined };
    }
    if (response.ok) {
      const token = readToken(await response.json());
      if (token === null) return { kind: 'failed', correlationId: undefined };
      authenticate(token);
      return { kind: 'ok' };
    }
    if (response.status === 401) return { kind: 'invalid' };
    if (response.status === 429) return { kind: 'locked' };
    const error = await toApiError(response);
    return { kind: 'failed', correlationId: error.correlationId };
  },

  /**
   * Ends this browser's session only (R5); the server revokes the refresh cookie. The local session
   * ends only when the server confirms (2xx) or the session is already gone (401). On a network or
   * server error the httpOnly cookie survives, so ending locally would let the next app start
   * restore the session silently (review 1, L-3): the caller shows the failure and stays put.
   */
  logout: async (): Promise<LogoutResult> => {
    const response = await logoutAcrossTabs();
    if (response === null) return { kind: 'failed', correlationId: undefined };
    if (!response.ok && response.status !== 401) {
      const error = await toApiError(response);
      return { kind: 'failed', correlationId: error.correlationId };
    }
    accessToken = null;
    setSnapshot({ status: 'anonymous', expired: false });
    return { kind: 'ok' };
  },

  /**
   * Fetch with the access token. On 401 it refreshes once and retries once; if that fails the
   * session is marked expired (→ login screen with the "oturum doldu" message).
   */
  authorizedFetch: async (path: string, init: RequestInit = {}): Promise<Response> => {
    if (accessToken === null && !(await refreshOnce())) {
      expire();
      throw new SessionExpiredError();
    }
    let response = await send(path, init);
    if (response.status !== 401) return response;
    if (!(await refreshOnce())) {
      expire();
      throw new SessionExpiredError();
    }
    response = await send(path, init);
    if (response.status === 401) {
      expire();
      throw new SessionExpiredError();
    }
    return response;
  },

  /** GET a JSON resource; non-success statuses become ApiError. */
  getJson: async <T,>(path: string): Promise<T> => {
    const response = await session.authorizedFetch(path, { headers: { Accept: 'application/json' } });
    if (!response.ok) throw await toApiError(response);
    return (await response.json()) as T;
  },
};

/** Test-only: put the store back into its initial state. */
export function resetSessionForTests(token: string | null = null): void {
  accessToken = token;
  refreshInFlight = null;
  bootstrapInFlight = null;
  snapshot = token === null ? initialSnapshot : { status: 'authenticated', expired: false };
  for (const listener of listeners) listener();
}
