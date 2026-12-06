import type { Ref } from 'react';
import type { MeResponse } from '../api/types';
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
  ref?: Ref<HTMLButtonElement>;
}

export function LogoutButton({ onLogout, busy, ref }: LogoutButtonProps) {
  return (
    <button ref={ref} type="button" className="button button--outline" onClick={onLogout} disabled={busy}>
      Çıkış
    </button>
  );
}

/** Logout did not reach the server: the session (and its cookie) still exists (review 1, L-3). */
export function LogoutError({ correlationId, className }: { correlationId: string | undefined; className?: string }) {
  return (
    <p role="alert" className={`message message--error${className === undefined ? '' : ` ${className}`}`}>
      Çıkış tamamlanamadı. Lütfen tekrar deneyin.
      {correlationId !== undefined && <> Destek kodu: {correlationId}</>}
    </p>
  );
}

interface TopBarProps {
  title: string;
  user: MeResponse | null;
  onLogout: () => void;
  loggingOut: boolean;
  logoutButtonRef: Ref<HTMLButtonElement>;
}

/** Desktop top bar: page title with period; user, role · organization, "Çıkış". */
export function TopBar({ title, user, onLogout, loggingOut, logoutButtonRef }: TopBarProps) {
  return (
    <header className="topbar">
      <p className="topbar__title">{title}</p>
      <div className="topbar__end">
        {user !== null && <UserSummary user={user} />}
        <LogoutButton ref={logoutButtonRef} onLogout={onLogout} busy={loggingOut} />
      </div>
    </header>
  );
}
