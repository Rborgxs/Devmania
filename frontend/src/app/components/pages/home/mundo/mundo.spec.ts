import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { Mundo, WORLD_GAME_FACTORY } from './mundo';
import { AuthService } from '../../../../services/auth';
import type { WorldBridge } from './world/world-game';

const manifest = { version: 2, tileSize: 16, skins: [], npcs: [], inimigos: [], pets: [], objects: [], maps: [] };

describe('Mundo', () => {
  let bridge: WorldBridge | null;
  let destroyed: boolean;
  let resumed: number;
  let skins: string[];
  let sizes: [number, number][];

  beforeEach(() => {
    bridge = null;
    destroyed = false;
    resumed = 0;
    skins = [];
    sizes = [];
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
              resize: (w: number, h: number) => sizes.push([w, h])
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
    expect(fixture.nativeElement.querySelector('.mundo__prompt')?.textContent).toContain('guarda-roupa');

    fixture.destroy();
    expect(destroyed).toBe(true);
  });

  it('opens a panel on interaction and resumes the game when it closes', async () => {
    const fixture = await open();
    bridge?.interact('perfil');
    fixture.detectChanges();
    expect(fixture.componentInstance.panel()).toBe('perfil');
    expect(fixture.nativeElement.querySelector('.mundo__panel-title')?.textContent).toContain('Perfil');

    fixture.componentInstance.closePanel();
    expect(fixture.componentInstance.panel()).toBeNull();
    expect(resumed).toBe(1);
  });

  it('screens that do not exist yet only show "em breve"', async () => {
    const fixture = await open();
    bridge?.interact('biblioteca');
    expect(fixture.componentInstance.panel()).toBeNull();
    expect(fixture.componentInstance.notice()).toBe('Biblioteca: em breve.');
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
});
