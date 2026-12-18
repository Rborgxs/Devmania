import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Router, provideRouter } from '@angular/router';
import { Mundo, WORLD_GAME_FACTORY } from './mundo';
import { WorldEvents } from './world/world-events';
import { AuthService } from '../../../../services/auth';
import type { WorldBridge } from './world/world-game';

describe('Mundo', () => {
  let bridge: WorldBridge | null;
  let destroyed: boolean;

  beforeEach(() => {
    bridge = null;
    destroyed = false;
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
            return { destroy: () => (destroyed = true) };
          }
        }
      ]
    });
  });

  it('opens a route door and shows "soon" for the others', async () => {
    const fixture = TestBed.createComponent(Mundo);
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    fixture.componentInstance.onDoor('oficina');
    expect(navigate).toHaveBeenCalledWith('/oficina');

    TestBed.inject(WorldEvents).door('biblioteca');
    expect(fixture.componentInstance.notice()).toBe('Biblioteca: em breve.');
  });

  it('passes the equipped pet to the game and shows the door prompt', async () => {
    const auth = TestBed.inject(AuthService);
    auth.player.set({ userId: 'u1', displayName: 'Arthur' } as never);
    const fixture = TestBed.createComponent(Mundo);
    fixture.detectChanges();
    await fixture.whenStable();

    const http = TestBed.inject(HttpTestingController);
    const weapon = { id: 4, slot: 'Weapon', layerOrder: 50, equipped: true };
    const cape = { id: 7, slot: 'Back', layerOrder: 10, equipped: true };
    const pet = { id: 19, slot: 'Pet', layerOrder: 0, equipped: true };
    http.expectOne(r => r.url.endsWith('/inventory')).flush({
      items: [{ item: weapon }, { item: cape }, { item: pet }],
      equipped: [{ slot: 'Weapon', itemId: 4 }, { slot: 'Back', itemId: 7 }, { slot: 'Pet', itemId: 19 }]
    });
    http.expectOne(r => r.url.endsWith('/pets')).flush([{ itemId: 19, sad: true }]);
    await fixture.whenStable();
    await new Promise(resolve => setTimeout(resolve));

    expect(bridge?.appearance).toEqual({ petItemId: 19, petSad: true });

    bridge?.prompt('E: entrar em Oficina');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mundo__prompt')?.textContent).toContain('entrar em Oficina');
    bridge?.prompt(null);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.mundo__prompt')).toBeNull();

    fixture.destroy();
    expect(destroyed).toBe(true);
  });
});
