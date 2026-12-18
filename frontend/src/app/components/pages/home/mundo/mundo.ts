import { Component, DestroyRef, ElementRef, InjectionToken, PLATFORM_ID, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import { forkJoin, firstValueFrom } from 'rxjs';
import { ShopApi } from '../../../../core/api/shop-api';
import { PetApi } from '../../../../core/api/pet-api';
import { AvatarAppearanceDto } from '../../../../core/api/world.models';
import { WorldClient } from '../../../../core/realtime/world-client';
import { HUBS, REALTIME_CHANNEL_FACTORY } from '../../../../core/realtime/realtime-channel';
import { AuthService } from '../../../../services/auth';
import { SocialService } from '../../../../services/social';
import { WalletService } from '../../../../services/wallet';
import { WorldEvents } from './world/world-events';
import { doorTarget } from './world/world-logic';
import type { WorldBridge, WorldGame } from './world/world-game';

/** Cria o jogo. O padrão carrega o Phaser sob demanda; os testes trocam por um falso. */
export type WorldGameFactory = (parent: HTMLElement, bridge: WorldBridge) => Promise<WorldGame>;

export const WORLD_GAME_FACTORY = new InjectionToken<WorldGameFactory>('WORLD_GAME_FACTORY', {
  providedIn: 'root',
  factory: () => async (parent, bridge) => (await import('./world/world-game')).createWorldGame(parent, bridge)
});

// O mapa em Phaser dentro da tela, com o HUD do jogador por cima. Só no navegador.
@Component({
  selector: 'app-mundo',
  standalone: true,
  host: { id: 'mundo' },
  templateUrl: './mundo.html',
  styleUrl: './mundo.css'
})
export class Mundo {
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  readonly social = inject(SocialService);
  readonly coins = inject(WalletService).coins;
  readonly player = this.auth.player;
  private readonly shopApi = inject(ShopApi);
  private readonly petApi = inject(PetApi);
  private readonly events = inject(WorldEvents);
  private readonly createChannel = inject(REALTIME_CHANNEL_FACTORY);
  private readonly createGame = inject(WORLD_GAME_FACTORY);

  private readonly host = viewChild.required<ElementRef<HTMLElement>>('game');

  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly prompt = signal<string | null>(null);

  private game: WorldGame | null = null;
  private noticeTimer: ReturnType<typeof setTimeout> | null = null;

  constructor() {
    const destroyRef = inject(DestroyRef);
    const subscription = this.events.doors.subscribe(destino => this.onDoor(destino));
    destroyRef.onDestroy(() => {
      subscription.unsubscribe();
      if (this.noticeTimer) clearTimeout(this.noticeTimer);
      this.game?.destroy();
      this.game = null;
    });

    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      afterNextRender(() => void this.start());
    }
  }

  onDoor(destino: string): void {
    const target = doorTarget(destino);
    if (!target) return;
    if (target.kind === 'route') {
      void this.router.navigateByUrl(target.path);
    } else if (target.kind === 'soon') {
      this.showNotice(`${target.label}: em breve.`);
    }
  }

  private async start(): Promise<void> {
    try {
      const player = this.auth.player();
      if (!player) {
        this.error.set('Entre na sua conta para abrir o mapa.');
        return;
      }

      const { inventory, pets } = await firstValueFrom(forkJoin({ inventory: this.shopApi.inventory(), pets: this.petApi.list() }));
      const petId = inventory.equipped.find(e => e.slot === 'Pet')?.itemId ?? null;
      const appearance: AvatarAppearanceDto = {
        petItemId: petId,
        petSad: pets.find(p => p.itemId === petId)?.sad ?? false
      };

      const bridge: WorldBridge = {
        me: { userId: player.userId, displayName: player.displayName },
        appearance,
        startScene: this.events.scene(),
        door: destino => this.events.door(destino),
        prompt: text => this.prompt.set(text),
        savePosition: (scene, position) => {
          this.events.scene.set(scene);
          this.events.savePosition(scene, position);
        },
        lastPosition: scene => this.events.lastPosition(scene),
        connectWorld: () => new WorldClient(this.createChannel(HUBS.world)),
        onError: message => this.showNotice(message)
      };

      this.game = await this.createGame(this.host().nativeElement, bridge);
    } catch {
      this.error.set('Não foi possível abrir o mapa agora. Tente de novo em instantes.');
    } finally {
      this.loading.set(false);
    }
  }

  private showNotice(text: string): void {
    this.notice.set(text);
    if (this.noticeTimer) clearTimeout(this.noticeTimer);
    this.noticeTimer = setTimeout(() => this.notice.set(null), 3500);
  }
}
