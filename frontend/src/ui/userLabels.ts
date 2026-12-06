import type { Role } from '../api/types';

const roleLabels: Record<Role, string> = {
  Owner: 'Sahip',
  Sales: 'Satış',
  Finance: 'Finans',
  Viewer: 'Görüntüleyici',
};

export function roleLabel(role: Role): string {
  return roleLabels[role];
}

/** "Ayşe Yılmaz" → "AY" (Turkish casing: "i" → "İ"). */
export function initials(name: string): string {
  return name
    .split(/\s+/)
    .filter((part) => part.length > 0)
    .slice(0, 2)
    .map((part) => part.charAt(0).toLocaleUpperCase('tr-TR'))
    .join('');
}
