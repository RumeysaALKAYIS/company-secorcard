import { useEffect, useSyncExternalStore } from 'react';
import { session, type SessionSnapshot } from './session';

/** Current session state; starts the silent cookie-based restore on first use. */
export function useSession(): SessionSnapshot {
  const snapshot = useSyncExternalStore(session.subscribe, session.getSnapshot);
  useEffect(() => {
    void session.bootstrap();
  }, []);
  return snapshot;
}
