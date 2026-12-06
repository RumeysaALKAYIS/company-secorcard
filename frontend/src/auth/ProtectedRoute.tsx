import type { ReactNode } from 'react';
import { Navigate } from 'react-router';
import { useSession } from './useSession';

function SessionPending() {
  return (
    <div className="session-pending" role="status">
      <span className="visually-hidden">Oturum denetleniyor</span>
    </div>
  );
}

/** Screens that need a session (R6): no session → /giris. */
export function ProtectedRoute({ children }: { children: ReactNode }) {
  const { status } = useSession();
  if (status === 'unknown') return <SessionPending />;
  if (status === 'anonymous') return <Navigate to="/giris" replace />;
  return children;
}

/** The login screen: a user who already has a session goes to /karne (R4). */
export function GuestOnlyRoute({ children }: { children: ReactNode }) {
  const { status } = useSession();
  if (status === 'unknown') return <SessionPending />;
  if (status === 'authenticated') return <Navigate to="/karne" replace />;
  return children;
}
