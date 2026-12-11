import { HttpResponse, http } from 'msw/http';
import { setupServer } from 'msw/node';
import type { LoginResponse, MeResponse, ProblemDetails, ScorecardSummary } from '../api/types';

// Stub data are typed by the generated API contract (src/api/schema.d.ts): a backend change that
// reshapes a response breaks these stubs at typecheck, not silently at runtime.

export const me: MeResponse = {
  userId: '01938f7a-0000-7000-8000-000000000001',
  fullName: 'Ayşe Yılmaz',
  email: 'ayse@demokurum-a.test',
  role: 'Owner',
  roleLabel: 'Sahip',
  organizationName: 'Demo Kurum A',
  periodLabel: '2026 Q4',
};

/** What the backend answers for an organization with no data yet (spec 0001, R7). */
export const emptySummary: ScorecardSummary = {
  periodLabel: '2026 Q4',
  currency: 'TRY',
  quarterTarget: { target: null, actual: null },
  openPipeline: null,
  monthNet: null,
  overdueCollections: null,
  monthlyTrend: [],
};

export function tokenResponse(token: string): LoginResponse {
  return { accessToken: token, expiresAt: '2026-12-06T09:15:00Z' };
}

export function problem(status: number, extra: ProblemDetails = {}): HttpResponse<ProblemDetails> {
  return HttpResponse.json(
    { type: 'about:blank', title: 'Hata', status, ...extra },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

/** A promise the test resolves itself — keeps a request pending to observe busy states. */
export function deferred(): { promise: Promise<void>; resolve: () => void } {
  let resolve: () => void = () => undefined;
  const promise = new Promise<void>((r) => {
    resolve = r;
  });
  return { promise, resolve };
}

/** Defaults: no refresh cookie (anonymous start), a signed-in user's me + empty summary. */
export const defaultHandlers = [
  http.post('/api/auth/refresh', () => problem(401)),
  http.post('/api/auth/logout', () => new HttpResponse(null, { status: 204 })),
  http.get('/api/me', () => HttpResponse.json(me)),
  http.get('/api/scorecard/summary', () => HttpResponse.json(emptySummary)),
];

export const server = setupServer(...defaultHandlers);
