import type { ReactNode } from 'react';
import { NavLink } from 'react-router';
import { DashboardIcon } from './icons';

/** Brief §5 information architecture; only Karne exists in this slice (spec 0001, R7). */
const upcomingItems = ['Teklif Hattı', 'İşler ve Gelir', 'Giderler', 'Hedefler'] as const;

export function Logo() {
  return (
    <p className="logo">
      <span className="logo__first">ŞİRKET</span> <span className="logo__second">KARNESİ</span>
    </p>
  );
}

interface SidebarProps {
  organizationName: string | undefined;
  /** Extra content at the bottom (the phone menu puts the user and "Çıkış" here). */
  footer?: ReactNode;
  className?: string;
  /** Called when a menu link is followed (closes the phone menu). */
  onNavigate?: () => void;
}

export function Sidebar({ organizationName, footer, className, onNavigate }: SidebarProps) {
  return (
    <aside className={['sidebar', className].filter(Boolean).join(' ')}>
      <Logo />
      <nav aria-label="Ana menü">
        <ul className="nav-list">
          <li>
            <NavLink to="/karne" className="nav-item nav-item--active" onClick={onNavigate}>
              <span className="nav-item__label">
                <DashboardIcon />
                Karne
              </span>
            </NavLink>
          </li>
          {upcomingItems.map((label) => (
            <li key={label}>
              <a role="link" aria-disabled="true" className="nav-item nav-item--disabled">
                {label} <span className="pill">yakında</span>
              </a>
            </li>
          ))}
        </ul>
      </nav>
      <div className="sidebar__footer">
        {footer}
        <p className="sidebar__version">Şirket Karnesi v1</p>
        {organizationName !== undefined && <p className="sidebar__org">{organizationName}</p>}
      </div>
    </aside>
  );
}
