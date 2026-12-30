import { Injectable, signal } from '@angular/core';

export const themes = [
  { id: 'light', label: 'Light' },
  { id: 'dark', label: 'Dark' },
  { id: 'classic', label: 'Classic' },
] as const;
export type Theme = (typeof themes)[number]['id'];

const storageKey = 'theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly current = signal<Theme>(this.stored());

  set(theme: Theme): void {
    this.current.set(theme);
    document.documentElement.dataset['theme'] = theme;
    try {
      localStorage.setItem(storageKey, theme);
    } catch {
    }
  }

  private stored(): Theme {
    try {
      const value = localStorage.getItem(storageKey);
      return themes.find((theme) => theme.id === value)?.id ?? 'light';
    } catch {
      return 'light';
    }
  }
}
