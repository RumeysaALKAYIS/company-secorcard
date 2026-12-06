import { HttpResponse, http } from 'msw/http';
import { setupServer } from 'msw/node';
import type { MeResponse, ProblemDetails, ScorecardSummary, TokenResponse } from '../api/types';

// Stub data follow the plan's API contract (TEMP types until OpenAPI codegen, plan step 5).

export const me: MeResponse = {
  name: 'Ayşe Yılmaz',
  role: 'Owner',
  organizationName: 'Demo Kurum A',
  periodLabel: '2026 Q4',
};

export const emptySummary: ScorecardSummary = {
  periodLabel: '2026 Q4',
  targetVsActual: null,
  openPipeline: null,
  monthNet: null,
  overdueCollections: null,
};

export function tokenResponse(token: string): TokenResponse {
  return { accessToken: { token, expirationDate: '2026-12-06T09:15:00Z' } };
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
