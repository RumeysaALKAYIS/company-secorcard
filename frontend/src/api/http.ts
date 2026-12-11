import type { ProblemDetails } from './types';

/** An API call that answered with a non-success status. */
export class ApiError extends Error {
  readonly status: number;
  readonly correlationId: string | undefined;
  readonly problem: ProblemDetails | undefined;

  constructor(status: number, problem: ProblemDetails | undefined, correlationId: string | undefined) {
    super(problem?.title ?? `HTTP ${status}`);
    this.name = 'ApiError';
    this.status = status;
    this.problem = problem;
    this.correlationId = correlationId;
  }
}

/** Absolute URL on the app's own origin (the dev server proxies /api to the WebAPI). */
export function apiUrl(path: string): string {
  return new URL(path, window.location.origin).toString();
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

async function readProblem(response: Response): Promise<ProblemDetails | undefined> {
  try {
    const body: unknown = await response.json();
    if (!isRecord(body)) return undefined;
    const pick = (key: string) => (typeof body[key] === 'string' ? body[key] : undefined);
    return {
      type: pick('type'),
      title: pick('title'),
      status: typeof body.status === 'number' ? body.status : undefined,
      detail: pick('detail'),
      correlationId: pick('correlationId'),
    };
  } catch {
    return undefined;
  }
}

/** Turns a non-success response into an ApiError (ProblemDetails + correlation id). */
export async function toApiError(response: Response): Promise<ApiError> {
  const problem = await readProblem(response);
  const correlationId = problem?.correlationId ?? response.headers.get('X-Correlation-Id') ?? undefined;
  return new ApiError(response.status, problem, correlationId);
}
