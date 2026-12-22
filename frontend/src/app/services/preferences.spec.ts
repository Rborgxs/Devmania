import { TestBed } from '@angular/core/testing';
import { PREFS_PREFIX, PreferencesService } from './preferences';
import { AuthService } from './auth';
import { PlayerMe } from '../core/api/api.models';

describe('PreferencesService', () => {
  beforeEach(() => {
    localStorage.clear();
    document.documentElement.classList.remove('prefs-reduce-motion', 'prefs-high-contrast');
  });

  function service(): PreferencesService {
    TestBed.configureTestingModule({});
    TestBed.inject(AuthService).setPlayer({ userId: 'u1' } as unknown as PlayerMe);
    return TestBed.inject(PreferencesService);
  }

  it('saves per user and survives a reload', () => {
    const prefs = service();
    prefs.set('music', 35);
    prefs.set('editorTheme', 'pergaminho');
    expect(JSON.parse(localStorage.getItem(`${PREFS_PREFIX}u1`)!)).toMatchObject({ music: 35, editorTheme: 'pergaminho' });

    TestBed.resetTestingModule();
    const again = service();
    expect(again.prefs().music).toBe(35);
    expect(again.monacoTheme()).toBe('vs');
  });

  it('applies reduce motion, high contrast and the text scale on the root', () => {
    const prefs = service();
    prefs.set('reduceMotion', true);
    prefs.set('highContrast', true);
    prefs.set('largeText', true);
    TestBed.tick();
    const root = document.documentElement;
    expect(root.classList.contains('prefs-reduce-motion')).toBe(true);
    expect(root.classList.contains('prefs-high-contrast')).toBe(true);
    expect(root.style.getPropertyValue('--font-scale')).toBe('1.15');

    prefs.set('reduceMotion', false);
    TestBed.tick();
    expect(root.classList.contains('prefs-reduce-motion')).toBe(false);
  });

  it('ignores broken data', () => {
    localStorage.setItem(`${PREFS_PREFIX}u1`, '{nope');
    expect(service().prefs().effects).toBe(80);
  });
});
