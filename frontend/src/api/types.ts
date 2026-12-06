// TEMP until OpenAPI codegen (plan step 5): hand-written from the plan's API contract.
// Step 5 replaces these with types generated into src/api/schema.d.ts.

export type Role = 'Owner' | 'Sales' | 'Finance' | 'Viewer';

export interface AccessToken {
  token: string;
  expirationDate: string;
}

/** POST /api/auth/login and POST /api/auth/refresh → 200 */
export interface TokenResponse {
  accessToken: AccessToken;
}

export interface LoginRequest {
  email: string;
  password: string;
}

/** GET /api/me */
export interface MeResponse {
  name: string;
  role: Role;
  organizationName: string;
  /** e.g. "2026 Q4" — computed by the server from the organization's fiscal year. */
  periodLabel: string;
}

/** GET /api/scorecard/summary — every figure is null in this slice (spec 0001, R7). */
export interface ScorecardSummary {
  periodLabel: string;
  targetVsActual: null;
  openPipeline: null;
  monthNet: null;
  overdueCollections: null;
}

/** RFC 7807 ProblemDetails with the server's correlation id extension. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  correlationId?: string;
}
