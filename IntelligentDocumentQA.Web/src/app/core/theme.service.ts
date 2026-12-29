import { Injectable, signal } from '@angular/core';

export const themes = [
  { id: 'light', label: 'Light' },
  { id: 'dark', label: 'Dark' },
  { id: 'classic', label: 'Classic' },
] as const;
export type Theme = (typeof themes)[number]['id'];

/** index.html applies the stored theme before the app starts, using the same key. */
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
      // Storage can be blocked; the theme then lasts until the page is reloaded.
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
