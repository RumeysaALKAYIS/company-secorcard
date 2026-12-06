import type { MeResponse } from '../api/types';
import { initials, roleLabel } from './userLabels';

export function UserSummary({ user }: { user: MeResponse }) {
  return (
    <div className="user">
      <div className="user__text">
        <p className="user__name">{user.name}</p>
        <p className="user__meta">
          {roleLabel(user.role)} · {user.organizationName}
        </p>
      </div>
      <span className="avatar" aria-hidden="true">
        {initials(user.name)}
      </span>
    </div>
  );
}

export function LogoutButton({ onLogout, busy }: { onLogout: () => void; busy: boolean }) {
  return (
    <button type="button" className="button button--outline" onClick={onLogout} disabled={busy}>
      Çıkış
    </button>
  );
}

interface TopBarProps {
  title: string;
  user: MeResponse | null;
  onLogout: () => void;
  loggingOut: boolean;
}

/** Desktop top bar: page title with period; user, role · organization, "Çıkış". */
export function TopBar({ title, user, onLogout, loggingOut }: TopBarProps) {
  return (
    <header className="topbar">
      <p className="topbar__title">{title}</p>
      <div className="topbar__end">
        {user !== null && <UserSummary user={user} />}
        <LogoutButton onLogout={onLogout} busy={loggingOut} />
      </div>
    </header>
  );
}
