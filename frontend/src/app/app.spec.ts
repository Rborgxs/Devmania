import { TestBed } from '@angular/core/testing';
import { Component } from '@angular/core';
import { Router, provideRouter } from '@angular/router';
import { App, ROUTE_LOADING_DELAY_MS } from './app';

@Component({ standalone: true, template: '' })
class Page {}

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    expect(app).toBeTruthy();
  });

  // O App é só a casca das rotas: cada tela (landing, login, Masmorra...) entra pelo router-outlet.
  it('should render the router outlet', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('router-outlet')).not.toBeNull();
  });

  it('shows the loading screen only on slow route changes and hides it when the navigation ends', async () => {
    vi.useFakeTimers();
    try {
      let finish!: () => void;
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({
        imports: [App],
        providers: [provideRouter([
          { path: 'rapida', component: Page },
          { path: 'pesada', loadComponent: () => new Promise<typeof Page>(resolve => (finish = () => resolve(Page))) }
        ])]
      });
      const fixture = TestBed.createComponent(App);
      const router = TestBed.inject(Router);
      const el = fixture.nativeElement as HTMLElement;

      await router.navigateByUrl('/rapida');
      await vi.advanceTimersByTimeAsync(ROUTE_LOADING_DELAY_MS + 10);
      fixture.detectChanges();
      expect(el.querySelector('app-loading-screen')).toBeNull();

      const heavy = router.navigateByUrl('/pesada');
      await vi.advanceTimersByTimeAsync(ROUTE_LOADING_DELAY_MS + 10);
      fixture.detectChanges();
      expect(el.querySelector('app-loading-screen')).not.toBeNull();

      finish();
      await vi.advanceTimersByTimeAsync(10);
      await heavy;
      fixture.detectChanges();
      expect(el.querySelector('app-loading-screen')).toBeNull();
    } finally {
      vi.useRealTimers();
    }
  });
});
