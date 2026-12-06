import { screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { resetSessionForTests } from '../auth/session';
import { setViewportWidth } from '../test/matchMedia';
import { renderApp } from '../test/renderApp';

function openKarneAt(width: number) {
  setViewportWidth(width);
  resetSessionForTests('erisim');
  return renderApp('/karne');
}

describe('AppShell (AC-9)', () => {
  it('≤640 px menü düğmesi', async () => {
    const { user } = openKarneAt(390);
    await screen.findByText('Karne — 2026 Q4');

    // Menu hidden behind the button.
    const menuButton = screen.getByRole('button', { name: 'Menüyü aç' });
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
    expect(screen.queryByRole('navigation', { name: 'Ana menü' })).toBeNull();

    // Opens: navigation, user and "Çıkış" are in the overlay.
    await user.click(menuButton);
    expect(menuButton.getAttribute('aria-expanded')).toBe('true');
    const menu = document.getElementById(menuButton.getAttribute('aria-controls') ?? '');
    expect(menu).not.toBeNull();
    const nav = within(menu as HTMLElement).getByRole('navigation', { name: 'Ana menü' });
    expect(within(nav).getByRole('link', { name: 'Karne' })).toBeTruthy();
    expect(within(menu as HTMLElement).getByText('Ayşe Yılmaz')).toBeTruthy();
    expect(within(menu as HTMLElement).getByRole('button', { name: 'Çıkış' })).toBeTruthy();

    // Closes with the close button; focus returns to the menu button.
    await user.click(screen.getByRole('button', { name: 'Menüyü kapat' }));
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
    expect(screen.queryByRole('navigation', { name: 'Ana menü' })).toBeNull();
    expect(document.activeElement).toBe(menuButton);

    // And with Escape.
    await user.click(menuButton);
    await user.keyboard('{Escape}');
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
  });

  it('geniş ekranda yan menü görünür, menü düğmesi yok', async () => {
    openKarneAt(1280);
    await screen.findByText('Karne — 2026 Q4');

    expect(screen.getByRole('navigation', { name: 'Ana menü' })).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Menüyü aç' })).toBeNull();
  });
});
