import { TestBed } from '@angular/core/testing';
import { Component } from '@angular/core';
import { Router, provideRouter } from '@angular/router';
import { App, ROUTE_LOADING_DELAY_MS } from './app';
import { SoundService } from './services/sfx';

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

  it('plays the click on any clickable thing (HUD links, tabs, switches), but not on disabled ones or appSfx', () => {
    const fixture = TestBed.createComponent(App);
    const sound = TestBed.inject(SoundService);
    const play = vi.spyOn(sound, 'play').mockImplementation(() => undefined);
    const host = document.createElement('div');
    host.innerHTML = '<a href="/arena" id="l">Arena</a><span role="tab" id="t">Aba</span><button id="b" disabled>x</button><button appSfx id="s">y</button><p id="p">texto</p>';
    document.body.appendChild(host);
    try {
      const click = (id: string) => document.getElementById(id)!.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true }));
      host.querySelector('#l')!.addEventListener('click', e => e.preventDefault());
      click('l');
      click('t');
      expect(play).toHaveBeenCalledTimes(2);
      click('b');
      click('s');
      click('p');
      expect(play).toHaveBeenCalledTimes(2);
      expect(play).toHaveBeenCalledWith('click');
    } finally {
      host.remove();
      fixture.destroy();
    }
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
