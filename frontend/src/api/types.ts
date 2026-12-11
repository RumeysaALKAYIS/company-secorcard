// Names for the generated API contract (plan 0001 step 5). Nothing here is hand-written: every type
// comes from `schema.d.ts`, which `tools/openapi-gen` generates from the backend's OpenAPI document
// (`frontend/openapi.json`). The `api-contract` check step fails when the two drift apart.
import type { components } from './schema';

type Schemas = components['schemas'];

export type LoginRequest = Schemas['LoginRequest'];
/** POST /api/auth/login → 200 */
export type LoginResponse = Schemas['LoggedHttpResponse'];
/** POST /api/auth/refresh → 200 */
export type RefreshResponse = Schemas['RefreshedHttpResponse'];
/** GET /api/me */
export type MeResponse = Schemas['MeResponse'];
/** GET /api/scorecard/summary — figures are null until later slices fill them (spec 0001, R7). */
export type ScorecardSummary = Schemas['ScorecardSummaryResponse'];
/** RFC 7807 ProblemDetails; the server adds `correlationId` and `code` extensions. */
export type ProblemDetails = Schemas['ProblemDetails'] & {
  // Extensions written by backend WebAPI.Errors.ProblemDetailsMiddleware; Swagger cannot describe them.
  correlationId?: string;
  code?: string;
};
