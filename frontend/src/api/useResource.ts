import { useCallback, useEffect, useState } from 'react';
import { SessionExpiredError, session } from '../auth/session';
import { ApiError } from './http';

export type ResourceState<T> =
  | { status: 'loading' }
  | { status: 'success'; data: T }
  | { status: 'error'; correlationId: string | undefined };

/**
 * GET a JSON resource with the session's token. `reload` repeats the request
 * (e.g. "Tekrar dene"). An expired session is not an error state: the route guard takes over.
 */
export function useResource<T>(path: string): { state: ResourceState<T>; reload: () => void } {
  const [attempt, setAttempt] = useState(0);
  const [state, setState] = useState<ResourceState<T>>({ status: 'loading' });

  useEffect(() => {
    let cancelled = false;
    session.getJson<T>(path).then(
      (data) => {
        if (!cancelled) setState({ status: 'success', data });
      },
      (error: unknown) => {
        if (cancelled || error instanceof SessionExpiredError) return;
        setState({ status: 'error', correlationId: error instanceof ApiError ? error.correlationId : undefined });
      },
    );
    return () => {
      cancelled = true;
    };
  }, [path, attempt]);

  const reload = useCallback(() => {
    setState({ status: 'loading' });
    setAttempt((n) => n + 1);
  }, []);

  return { state, reload };
}
