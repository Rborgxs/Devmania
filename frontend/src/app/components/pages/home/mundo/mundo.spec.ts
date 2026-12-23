import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { Mundo, WORLD_GAME_FACTORY } from './mundo';
import { AuthService } from '../../../../services/auth';
import { LayoutService } from '../../../../services/layout';
import type { WorldBridge } from './world/world-game';
import { WORLD_SESSION_PREFIX } from './world/world-events';

const manifest = { version: 2, tileSize: 16, skins: [], npcs: [], inimigos: [], pets: [], objects: [], maps: [] };

describe('Mundo', () => {
  let bridge: WorldBridge | null;
  let destroyed: boolean;
  let resumed: number;
  let skins: string[];
  let sizes: [number, number][];
  let left: string[];
  let sent: [string, string][];
  let pets: [string | null, boolean][];

  beforeEach(() => {
    sessionStorage.clear();
    bridge = null;
    destroyed = false;
    resumed = 0;
    skins = [];
    sizes = [];
    left = [];
    sent = [];
    pets = [];
    TestBed.configureTestingModule({
      imports: [Mundo],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: WORLD_GAME_FACTORY,
          useValue: async (_: HTMLElement, b: WorldBridge) => {
            bridge = b;
            return {
              destroy: () => (destroyed = true),
              resume: () => resumed++,
              changeSkin: (id: string) => skins.push(id),
              changePet: (asset: string | null, sad: boolean) => pets.push([asset, sad]),
              resize: (w: number, h: number) => sizes.push([w, h]),
              leave: (destino: string) => left.push(destino),
              switchRoom: () => undefined,
              sendChat: (text: string) => (sent.push(['mesa', text]), Promise.resolve()),
              sendGeneralChat: (text: string) => (sent.push(['geral', text]), Promise.resolve())
            };
          }
        }
      ]
    });
  });

  async function open() {
    const auth = TestBed.inject(AuthService);
    auth.player.set({ userId: 'u1', displayName: 'Arthur', skin: 'orc-2' } as never);
    const fixture = TestBed.createComponent(Mundo);
    fixture.detectChanges();
    await fixture.whenStable();

    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/game/manifest.json').flush(manifest);
    http.expectOne(r => r.url.endsWith('/inventory')).flush({
      items: [{ item: { id: 43, slot: 'Pet', assetUrl: 'ovelha', equipped: true } }],
      equipped: [{ slot: 'Skin', itemId: 33 }, { slot: 'Pet', itemId: 43 }]
    });
    http.expectOne(r => r.url.endsWith('/pets')).flush([{ itemId: 43, sad: true }]);
    await fixture.whenStable();
    await new Promise(resolve => setTimeout(resolve));
    return fixture;
  }

  it('has no corner HUD (it lives in the top bar now) and resizes the game with its container', async () => {
    const fixture = await open();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.hud')).toBeNull();

    const container = el.querySelector('.mundo__game')!;
    const stub = (globalThis as unknown as { ResizeObserverStub: { trigger(t: Element, w: number, h: number): void } }).ResizeObserverStub;
    stub.trigger(container, 1440.6, 696.2);
    stub.trigger(container, 0, 0); // escondido: ignora
    expect(sizes).toEqual([[1440, 696]]);
  });

  it('starts the game with the equipped skin and pet, and shows the prompt', async () => {
    const fixture = await open();
    expect(bridge?.appearance).toEqual({ skin: 'orc-2', pet: 'ovelha', petSad: true });
    expect(bridge?.startMap).toBe('mundo');

    bridge?.prompt('E: guarda-roupa');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mundo__prompt')?.textContent).toContain('Guarda-roupa');

    fixture.destroy();
    expect(destroyed).toBe(true);
  });

  it('opens a panel on interaction and resumes the game when it closes', async () => {
    const fixture = await open();
    bridge?.interact('skins');
    fixture.detectChanges();
    expect(fixture.componentInstance.panel()).toBe('skins');
    expect(fixture.nativeElement.querySelector('.mundo__panel-title')?.textContent).toContain('Guarda-roupa');

    fixture.componentInstance.closePanel();
    expect(fixture.componentInstance.panel()).toBeNull();
    expect(resumed).toBe(1);
  });

  it.each(['biblioteca', 'academia', 'pets', 'loja'] as const)('opens the %s building as a full-screen layer and hides the HUD', async name => {
    const fixture = await open();
    bridge?.interact(name);
    fixture.detectChanges();
    expect(fixture.componentInstance.building()).toBe(name);
    expect(fixture.componentInstance.panel()).toBeNull();
    expect(fixture.nativeElement.querySelector('app-building-shell')).not.toBeNull();
    expect(TestBed.inject(LayoutService).hudHidden()).toBe(true);
  });

  it('"Voltar ao mapa" and Esc close the building and resume the game', async () => {
    const fixture = await open();
    bridge?.interact('biblioteca');
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('.building__back') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(fixture.componentInstance.building()).toBeNull();
    expect(resumed).toBe(1);
    expect(TestBed.inject(LayoutService).hudHidden()).toBe(false);

    bridge?.interact('biblioteca');
    fixture.detectChanges();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(fixture.componentInstance.building()).toBeNull();
    expect(resumed).toBe(2);
  });

  it('the wardrobe still opens in the modal', async () => {
    const fixture = await open();
    bridge?.interact('skins');
    expect(fixture.componentInstance.panel()).toBe('skins');
    expect(fixture.componentInstance.building()).toBeNull();
  });

  it('in the tavern map, switches to rooms | game | chat without the HUD, and "Sair da taberna" leaves by the door', async () => {
    const fixture = await open();
    bridge?.mapChanged('taberna');
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(r => r.url.endsWith('/tavern/rooms/papo/chat')).flush([
      { id: 1, channel: 'taberna:papo', userId: 'u2', displayName: 'NoiteDev', text: 'oi!', createdAt: '2026-12-22T01:38:00Z' }
    ]);
    http.expectOne(r => r.url.endsWith('/tavern/rooms/geral/chat')).flush([
      { id: 9, channel: 'taberna:geral', userId: 'u4', displayName: 'Lambda', text: 'boa noite, Taberna', createdAt: '2026-12-22T01:30:00Z' }
    ]);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.mundo--taberna')).not.toBeNull();
    expect(TestBed.inject(LayoutService).hudHidden()).toBe(true);
    expect(el.querySelector('.mundo__table-name')!.textContent).toContain('Mesa do Papo livre');

    // Entra no Geral; a mesa fica na outra aba, com as linhas separadas por canal.
    expect(el.querySelector('.chat__tab[aria-selected="true"]')!.textContent).toContain('Geral');
    expect(Array.from(el.querySelectorAll('.msg__text')).map(m => m.textContent)).toEqual(['boa noite, Taberna']);
    bridge?.chat({ id: 10, channel: 'taberna:geral', userId: 'u5', displayName: 'Pixel', text: 'de outra sala', createdAt: '2026-12-22T01:40:00Z' });
    bridge?.chat({ id: 2, channel: 'taberna:papo', userId: 'u2', displayName: 'NoiteDev', text: 'na mesa', createdAt: '2026-12-22T01:41:00Z' });
    fixture.detectChanges();
    expect(Array.from(el.querySelectorAll('.msg__text')).map(m => m.textContent)).toEqual(['boa noite, Taberna', 'de outra sala']);

    const input = el.querySelector('.chat__input') as HTMLInputElement;
    input.value = 'olá a todos';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    (el.querySelector('.chat__form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    expect(sent).toEqual([['geral', 'olá a todos']]);

    (el.querySelector('.chat__tab[data-tab="mesa"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(Array.from(el.querySelectorAll('.msg__text')).map(m => m.textContent)).toEqual(['oi!', 'na mesa']);

    bridge?.presence?.({ kind: 'snapshot', players: [{ userId: 'u2', displayName: 'NoiteDev', skin: 'monstro-1' }] });
    bridge?.presence?.({ kind: 'joined', players: [{ userId: 'u3', displayName: 'Closura', skin: 'orc-1' }] });
    fixture.detectChanges();
    expect(el.querySelector('.mundo__table-count')!.textContent).toContain('3 na sala');
    expect(Array.from(el.querySelectorAll('.chat__notice')).map(n => n.textContent)).toContain('— Closura entrou na sala —');

    (el.querySelector('.rooms__leave') as HTMLButtonElement).click();
    expect(left).toEqual(['mundo']);

    bridge?.mapChanged('mundo');
    fixture.detectChanges();
    expect(el.querySelector('.mundo--taberna')).toBeNull();
    expect(TestBed.inject(LayoutService).hudHidden()).toBe(false);
  });

  it('in the own house, shows residents | game | house chat without the HUD, and the owner can invite', async () => {
    const fixture = await open();
    bridge?.mapChanged('casa');
    bridge?.presence?.({ kind: 'snapshot', players: [{ userId: 'u2', displayName: 'NoiteDev', skin: 'monstro-1', joinedAt: '2026-12-22T12:12:00Z' }] });
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.mundo--casa')).not.toBeNull();
    expect(TestBed.inject(LayoutService).hudHidden()).toBe(true);
    expect(el.querySelector('.mundo__table-name')!.textContent).toContain('Sua casa');
    expect(el.querySelector('.mundo__table-count')!.textContent).toContain('2 na casa');
    expect(el.querySelector('.chat__title')!.textContent).toContain('Conversa da casa');
    const names = Array.from(el.querySelectorAll('.resident__name')).map(n => n.textContent!.trim());
    expect(names[0]).toContain('Arthur');
    expect(names[0]).toContain('Dono');

    bridge?.presence?.({ kind: 'joined', players: [{ userId: 'u3', displayName: 'Closura', skin: 'orc-1' }] });
    fixture.detectChanges();
    expect(Array.from(el.querySelectorAll('.chat__notice')).map(n => n.textContent)).toContain('— Closura entrou na casa —');

    const invite = el.querySelector('.side__invite') as HTMLButtonElement;
    expect(invite.textContent).toContain('Convidar amigos');
    invite.click();
    fixture.detectChanges();
    expect(el.querySelector('app-friends-dialog')).not.toBeNull();
    fixture.componentInstance.closeFriends();
    fixture.detectChanges();
    expect(el.querySelector('app-friends-dialog')).toBeNull();

    bridge?.interact('convidar');
    fixture.detectChanges();
    expect(el.querySelector('app-friends-dialog')).not.toBeNull();
  });

  it('the house table has no interaction anymore', async () => {
    const fixture = await open();
    bridge?.mapChanged('casa');
    bridge?.interact('perfil');
    fixture.detectChanges();
    expect(fixture.componentInstance.panel()).toBeNull();
    expect(fixture.nativeElement.querySelector('.mundo__panel-title')).toBeNull();
  });

  it('a visitor sees "Casa de X", no invite button, and the board only warns', async () => {
    const fixture = await open();
    (fixture.componentInstance as unknown as { visiting: string }).visiting = 'u9';
    bridge?.mapChanged('casa');
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne(r => r.url.endsWith('/players/u9/profile'))
      .flush({ profile: { displayName: 'Lia', pet: null } });
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.mundo__table-name')!.textContent).toContain('Casa de Lia');
    expect(el.querySelector('.side__invite')).toBeNull();
    bridge?.interact('convidar');
    fixture.detectChanges();
    expect(el.querySelector('app-friends-dialog')).toBeNull();
    expect(el.textContent).toContain('Só o dono convida para esta casa.');
    expect(resumed).toBe(1);
  });

  it('joins the tavern room and the house room of the player', async () => {
    const fixture = await open();
    expect(bridge?.roomFor('taberna')).toBe(`taberna:${fixture.componentInstance.tavernTheme()}`);
    expect(bridge?.roomFor('casa')).toBe('casa:u1');
    expect(bridge?.roomFor('mundo')).toBeNull();
    expect(bridge?.startSpawn).toBeNull();
    fixture.destroy();
  });

  it('swaps the skin in the game when the equipped skin changes', async () => {
    const fixture = await open();
    TestBed.inject(AuthService).player.update(p => ({ ...p!, skin: 'cavaleiro-3' }));
    fixture.detectChanges();
    expect(skins).toContain('cavaleiro-3');
  });

  // Depois do F5 o perfil ainda não chegou: o mapa espera o /me em vez de dar erro.
  it('after a reload waits for the player and then starts the game', async () => {
    localStorage.setItem('devmania.session', JSON.stringify({ token: 't', expiresAt: new Date(Date.now() + 3_600_000).toISOString() }));
    try {
      const fixture = TestBed.createComponent(Mundo);
      fixture.detectChanges();
      await fixture.whenStable();
      const http = TestBed.inject(HttpTestingController);
      http.expectOne(r => r.url.endsWith('/players/me')).flush({ userId: 'u1', displayName: 'Arthur', skin: 'orc-2', gold: 0, jewels: 0 });
      await new Promise(resolve => setTimeout(resolve));
      http.expectOne('/game/manifest.json').flush(manifest);
      http.expectOne(r => r.url.endsWith('/inventory')).flush({ items: [], equipped: [] });
      http.expectOne(r => r.url.endsWith('/pets')).flush([]);
      await fixture.whenStable();
      await new Promise(resolve => setTimeout(resolve));
      expect(bridge).not.toBeNull();
      expect(fixture.componentInstance.error()).toBeNull();
    } finally {
      localStorage.removeItem('devmania.session');
    }
  });

  it('reopens the map saved in this tab (F5 inside the tavern)', async () => {
    sessionStorage.setItem(`${WORLD_SESSION_PREFIX}u1`, JSON.stringify({ map: 'taberna', positions: { taberna: { x: 40, y: 50 } } }));
    await open();
    expect(bridge?.startMap).toBe('taberna');
    expect(bridge?.lastPosition('taberna')).toEqual({ x: 40, y: 50 });
  });

  it('keeps the open building in the URL and reopens it from ?predio=', async () => {
    const fixture = await open();
    const router = TestBed.inject(Router);
    bridge?.interact('academia');
    await fixture.whenStable();
    expect(router.url).toContain('predio=academia');
    fixture.componentInstance.closeBuilding();
    await fixture.whenStable();
    expect(router.url).not.toContain('predio');

    await router.navigateByUrl('/?predio=pets');
    fixture.detectChanges();
    expect(fixture.componentInstance.building()).toBe('pets');
  });

  it('destroys a game that finishes loading after the screen is gone', async () => {
    let finish: (() => void) | null = null;
    let lateDestroyed = false;
    TestBed.overrideProvider(WORLD_GAME_FACTORY, {
      useValue: () => new Promise(resolve => (finish = () => resolve({ destroy: () => (lateDestroyed = true) } as never)))
    });
    const fixture = await open();
    fixture.destroy();
    finish!();
    await new Promise(resolve => setTimeout(resolve));
    expect(lateDestroyed).toBe(true);
  });

  it('Esc closes the top layer first: friends, then the building', async () => {
    const fixture = await open();
    const mundo = fixture.componentInstance;
    bridge?.interact('academia');
    mundo.friendsOpen.set(true);
    fixture.detectChanges();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(mundo.friendsOpen()).toBe(false);
    expect(mundo.building()).toBe('academia');

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(mundo.building()).toBeNull();
    expect(resumed).toBe(2);
  });
  it('a saved map that left the game (the Temple) opens the world instead of a black screen', async () => {
    sessionStorage.setItem(`${WORLD_SESSION_PREFIX}u1`, JSON.stringify({ map: 'templo', positions: { templo: { x: 1, y: 1 }, mundo: { x: 5, y: 6 } } }));
    await open();
    expect(bridge?.startMap).toBe('mundo');
    expect(bridge?.lastPosition('templo')).toBeNull();
    expect(bridge?.lastPosition('mundo')).toEqual({ x: 5, y: 6 });
  });

  it('opens the map even when the pets or the inventory fail (pet is only decoration)', async () => {
    const errors = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    TestBed.inject(AuthService).player.set({ userId: 'u1', displayName: 'Arthur', skin: 'orc-2' } as never);
    const fixture = TestBed.createComponent(Mundo);
    fixture.detectChanges();
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/game/manifest.json').flush(manifest);
    http.expectOne(r => r.url.endsWith('/inventory')).flush({ items: [], equipped: [] });
    http.expectOne(r => r.url.endsWith('/pets')).flush({ code: 'internal_error' }, { status: 500, statusText: 'Erro' });
    await fixture.whenStable();
    await new Promise(resolve => setTimeout(resolve));

    expect(bridge).not.toBeNull();
    expect(bridge?.appearance.pet).toBeNull();
    expect(fixture.componentInstance.error()).toBeNull();
    expect(errors).toHaveBeenCalled();
    errors.mockRestore();
  });

  it('keeps the loading screen until the map is built, following the real progress', async () => {
    const fixture = await open();
    const mundo = fixture.componentInstance;
    const el = fixture.nativeElement as HTMLElement;
    expect(mundo.loading()).toBe(true);
    bridge?.progress?.(0.5);
    fixture.detectChanges();
    expect(mundo.progress()).toBe(0.5);
    expect(el.querySelector('app-loading-screen [role="progressbar"]')!.getAttribute('aria-valuenow')).toBe('50');
    bridge?.ready?.();
    fixture.detectChanges();
    expect(mundo.loading()).toBe(false);
    expect(el.querySelector('app-loading-screen')).toBeNull();
  });

  it('a map that fails to load shows a friendly error, and "Tentar de novo" creates the game again', async () => {
    const errors = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const fixture = await open();
    const first = bridge;
    first?.fatal?.('O mapa mundo não carregou.');
    fixture.detectChanges();
    expect(destroyed).toBe(true);
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('[role="alert"]')!.textContent).toContain('não carregou');

    (el.querySelector('.mundo__retry') as HTMLButtonElement).click();
    await fixture.whenStable();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(r => r.url.endsWith('/inventory')).flush({ items: [], equipped: [] });
    http.expectOne(r => r.url.endsWith('/pets')).flush([]);
    await fixture.whenStable();
    await new Promise(resolve => setTimeout(resolve));
    fixture.detectChanges();
    expect(bridge).not.toBe(first);
    expect(fixture.componentInstance.error()).toBeNull();
    errors.mockRestore();
  });

  it('a game that fails to start logs the detail and offers "Tentar de novo"', async () => {
    const errors = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    TestBed.overrideProvider(WORLD_GAME_FACTORY, { useValue: () => Promise.reject(new Error('WebGL off')) });
    const fixture = await open();
    fixture.detectChanges();
    expect(fixture.componentInstance.error()).toContain('Não foi possível abrir o mapa');
    expect((fixture.nativeElement as HTMLElement).querySelector('.mundo__retry')).not.toBeNull();
    expect(errors).toHaveBeenCalledWith('[mundo] o mapa não abriu', expect.any(Error));
    errors.mockRestore();
  });

  it('creates the game only once, and leaving and coming back creates a fresh one', async () => {
    let created = 0;
    TestBed.overrideProvider(WORLD_GAME_FACTORY, {
      useValue: async (_: HTMLElement, b: WorldBridge) => {
        created++;
        bridge = b;
        return { destroy: () => (destroyed = true), resume: () => undefined, changeSkin: () => undefined, resize: () => undefined } as never;
      }
    });
    const fixture = await open();
    fixture.detectChanges();
    await fixture.whenStable();
    expect(created).toBe(1);
    fixture.destroy();
    expect(destroyed).toBe(true);

    const again = TestBed.createComponent(Mundo);
    again.detectChanges();
    await again.whenStable();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(r => r.url.endsWith('/inventory')).flush({ items: [], equipped: [] });
    http.expectOne(r => r.url.endsWith('/pets')).flush([]);
    await again.whenStable();
    await new Promise(resolve => setTimeout(resolve));
    expect(created).toBe(2);
  });

  it('taking a pet along at the Vet makes it follow the player on the map right away, without reloading', async () => {
    const fixture = await open();
    bridge?.interact('pets');
    fixture.detectChanges();
    fixture.componentInstance.onPetChanged({ asset: 'galo', sad: false });
    expect(pets).toEqual([['galo', false]]);
  });
});
