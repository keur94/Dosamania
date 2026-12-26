import { Injectable, signal } from '@angular/core';

const THEME_STORAGE_KEY = 'dosamania-theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly isDark = signal<boolean>(true);

  constructor() {
    this.initTheme();

    if (typeof window !== 'undefined') {
      window.addEventListener('storage', (event: StorageEvent) => {
        if (event.key === THEME_STORAGE_KEY && (event.newValue === 'dark' || event.newValue === 'light')) {
          this.applyTheme(event.newValue === 'dark', false);
        }
      });
    }
  }

  private initTheme(): void {
    let saved: string | null = null;
    try {
      saved = typeof localStorage !== 'undefined' ? localStorage.getItem(THEME_STORAGE_KEY) : null;
    } catch {
      saved = null;
    }

    if (saved === 'light' || saved === 'dark') {
      this.applyTheme(saved === 'dark', false);
    } else {
      // High-contrast dark theme by default for dim dining rooms & kitchen monitors
      this.applyTheme(true, false);
    }
  }

  toggleTheme(): void {
    this.setTheme(!this.isDark());
  }

  setTheme(dark: boolean): void {
    this.applyTheme(dark, true);
  }

  private applyTheme(dark: boolean, persist: boolean): void {
    this.isDark.set(dark);

    if (persist && typeof localStorage !== 'undefined') {
      try {
        localStorage.setItem(THEME_STORAGE_KEY, dark ? 'dark' : 'light');
      } catch {
        // Ignore storage errors when site data is restricted
      }
    }

    if (typeof document !== 'undefined') {
      const scheme = dark ? 'dark' : 'light';
      document.documentElement.classList.toggle('dark', dark);
      const meta = document.querySelector('meta[name="color-scheme"]');
      if (meta) {
        meta.setAttribute('content', scheme);
      }
    }
  }
}
