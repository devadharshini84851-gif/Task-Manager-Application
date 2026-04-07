import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

export type Theme = 'light' | 'dark';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly storageKey = 'tm_theme';
  private theme$ = new BehaviorSubject<Theme>(this.getStoredTheme());

  constructor() {
    this.applyTheme(this.theme$.value);
  }

  get currentTheme$() {
    return this.theme$.asObservable();
  }

  get currentTheme(): Theme {
    return this.theme$.value;
  }

  toggleTheme(): void {
    const next: Theme = this.theme$.value === 'light' ? 'dark' : 'light';
    this.setTheme(next);
  }

  setTheme(theme: Theme): void {
    localStorage.setItem(this.storageKey, theme);
    this.applyTheme(theme);
    this.theme$.next(theme);
  }

  private getStoredTheme(): Theme {
    return (localStorage.getItem(this.storageKey) as Theme) || 'light';
  }

  private applyTheme(theme: Theme): void {
    document.documentElement.setAttribute('data-theme', theme);
  }
}
