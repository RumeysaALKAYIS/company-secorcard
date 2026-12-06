import type { Ref } from 'react';
import type { MeResponse } from '../api/types';
import { AlertIcon } from './icons';
import { initials } from './userLabels';

export function UserSummary({ user }: { user: MeResponse }) {
  return (
    <div className="user">
      <div className="user__text">
        <p className="user__name">{user.fullName}</p>
        <p className="user__meta">
          {user.roleLabel} · {user.organizationName}
        </p>
      </div>
      <span className="avatar" aria-hidden="true">
        {initials(user.fullName)}
      </span>
    </div>
  );
}

interface LogoutButtonProps {
  onLogout: () => void;
  busy: boolean;
  /** "dark" on the phone menu (mockup: dark-outlined button). */
  tone?: 'light' | 'dark';
  ref?: Ref<HTMLButtonElement>;
}

export function LogoutButton({ onLogout, busy, ref, tone = 'light' }: LogoutButtonProps) {
  return (
    <button
      ref={ref}
      type="button"
      className={tone === 'dark' ? 'button button--ghost' : 'button button--outline'} onClick={onLogout} disabled={busy}>
      Çıkış
    </button>
  );
}

/** Logout did not reach the server: the session (and its cookie) still exists (review 1, L-3). */
export function LogoutError({ correlationId, className }: { correlationId: string | undefined; className?: string }) {
  return (
    <p role="alert" className={`message message--error${className === undefined ? '' : ` ${className}`}`}>
      <AlertIcon />
      <span>
        Çıkış tamamlanamadı. Lütfen tekrar deneyin.
        {correlationId !== undefined && <> Destek kodu: {correlationId}</>}
      </span>
    </p>
  );
}

/** GET /api/me failed: the header says so and offers a retry (review 1, L-4). */
export function MeError({
  correlationId,
  onRetry,
  tone,
}: {
  correlationId: string | undefined;
  onRetry: () => void;
  tone: 'light' | 'dark';
}) {
  return (
    <div className={`me-error me-error--${tone}`}>
      <p role="alert" className="me-error__text">
        Kullanıcı bilgisi yüklenemedi
        {correlationId !== undefined && (
          <>
            {' '}
            · Destek kodu: <code className="correlation-id">{correlationId}</code>
          </>
        )}
      </p>
      <button
        type="button"
        className={tone === 'dark' ? 'button button--ghost' : 'button button--outline'}
        onClick={onRetry}
      >
        Tekrar dene
      </button>
    </div>
  );
}

/** State of GET /api/me as the header shows it. */
export type MeView =
  | { status: 'loading' }
  | { status: 'success'; user: MeResponse }
  | { status: 'error'; correlationId: string | undefined; onRetry: () => void };

interface TopBarProps {
  title: string;
  me: MeView;
  onLogout: () => void;
  loggingOut: boolean;
  logoutButtonRef: Ref<HTMLButtonElement>;
}

/** Desktop top bar: page title with period; user, role · organization, "Çıkış". */
export function TopBar({ title, me, onLogout, loggingOut, logoutButtonRef }: TopBarProps) {
  return (
    <header className="topbar">
      <p className="topbar__title">{title}</p>
      <div className="topbar__end">
        {me.status === 'success' && <UserSummary user={me.user} />}
        {me.status === 'error' && <MeError tone="light" correlationId={me.correlationId} onRetry={me.onRetry} />}
        <LogoutButton ref={logoutButtonRef} onLogout={onLogout} busy={loggingOut} />
      </div>
    </header>
  );
}
