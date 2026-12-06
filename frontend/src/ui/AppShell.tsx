import { useEffect, useRef, useState, type KeyboardEvent, type ReactNode } from 'react';
import { useNavigate } from 'react-router';
import type { MeResponse } from '../api/types';
import { useResource } from '../api/useResource';
import { session } from '../auth/session';
import { Logo, Sidebar } from './Sidebar';
import { LogoutButton, LogoutError, TopBar, UserSummary } from './TopBar';
import { PHONE_QUERY, useMediaQuery } from './useMediaQuery';

interface AppShellProps {
  /** Page name; the period from /api/me is appended ("Karne — 2026 Q4"). */
  pageTitle: string;
  children: ReactNode;
}

/** Signed-in layout: sidebar + top bar on desktop; a menu button and overlay at ≤ 640 px. */
export function AppShell({ pageTitle, children }: AppShellProps) {
  const isPhone = useMediaQuery(PHONE_QUERY);
  const { state: me } = useResource<MeResponse>('/api/me');
  const [menuOpen, setMenuOpen] = useState(false);
  const [loggingOut, setLoggingOut] = useState(false);
  const [logoutFailure, setLogoutFailure] = useState<{ correlationId: string | undefined } | null>(null);
  const menuButtonRef = useRef<HTMLButtonElement>(null);
  const logoutButtonRef = useRef<HTMLButtonElement>(null);
  const navigate = useNavigate();

  const user = me.status === 'success' ? me.data : null;
  const title = user === null ? pageTitle : `${pageTitle} — ${user.periodLabel}`;

  const logout = () => {
    setLoggingOut(true);
    setLogoutFailure(null);
    void session.logout().then((result) => {
      if (result.kind === 'ok') {
        void navigate('/giris', { replace: true });
        return;
      }
      // The session still exists on the server: stay here, say so, keep "Çıkış" usable.
      setLoggingOut(false);
      setLogoutFailure({ correlationId: result.correlationId });
    });
  };

  // The busy (disabled) button lost focus; give it back once it is enabled again.
  useEffect(() => {
    if (logoutFailure !== null) logoutButtonRef.current?.focus();
  }, [logoutFailure]);

  const closeMenu = () => {
    setMenuOpen(false);
    menuButtonRef.current?.focus();
  };

  const onMenuKeyDown = (event: KeyboardEvent) => {
    if (event.key === 'Escape') closeMenu();
  };

  return (
    <div className={isPhone ? 'shell shell--phone' : 'shell'}>
      {!isPhone && <Sidebar className="sidebar--desktop" organizationName={user?.organizationName} />}
      <div className="shell__main">
        {isPhone ? (
          <header className="phonebar">
            <button
              ref={menuButtonRef}
              type="button"
              className="menu-button"
              aria-label="Menüyü aç"
              aria-expanded={menuOpen}
              aria-controls="mobile-menu"
              onClick={() => {
                setMenuOpen((open) => !open);
              }}
            >
              <span className="menu-button__icon" aria-hidden="true" />
            </button>
            <Logo />
            <p className="phonebar__title">{title}</p>
          </header>
        ) : (
          <TopBar
            title={title}
            user={user}
            onLogout={logout}
            loggingOut={loggingOut}
            logoutButtonRef={logoutButtonRef}
          />
        )}
        {logoutFailure !== null && !(isPhone && menuOpen) && (
          <LogoutError className="shell__notice" correlationId={logoutFailure.correlationId} />
        )}
        {isPhone && menuOpen && (
          <div id="mobile-menu" className="mobile-menu" onKeyDown={onMenuKeyDown}>
            <button type="button" className="button button--ghost mobile-menu__close" onClick={closeMenu} autoFocus>
              Menüyü kapat
            </button>
            <Sidebar
              className="sidebar--overlay"
              organizationName={user?.organizationName}
              onNavigate={closeMenu}
              footer={
                <div className="mobile-menu__account">
                  {user !== null && <UserSummary user={user} />}
                  <LogoutButton ref={logoutButtonRef} onLogout={logout} busy={loggingOut} />
                  {logoutFailure !== null && <LogoutError correlationId={logoutFailure.correlationId} />}
                </div>
              }
            />
          </div>
        )}
        <main className="content">{children}</main>
      </div>
    </div>
  );
}
