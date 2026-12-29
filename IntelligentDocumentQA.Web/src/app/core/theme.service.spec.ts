import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme.service';

describe('ThemeService', () => {
  afterEach(() => localStorage.clear());

  it('applies and remembers the chosen theme', () => {
    TestBed.inject(ThemeService).set('dark');
    expect(document.documentElement.dataset['theme']).toBe('dark');
    TestBed.resetTestingModule();
    expect(TestBed.inject(ThemeService).current()).toBe('dark');
  });

  it('falls back to light for an unknown stored value', () => {
    localStorage.setItem('theme', 'neon');
    expect(TestBed.inject(ThemeService).current()).toBe('light');
  });
});
