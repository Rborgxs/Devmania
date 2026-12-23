import { Component, DestroyRef, ElementRef, InjectionToken, Injector, PLATFORM_ID, afterNextRender, computed, effect, inject, signal, untracked, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ShopApi } from '../../../../core/api/shop-api';
import { PetApi } from '../../../../core/api/pet-api';
import { AvatarAppearanceDto, PetDto } from '../../../../core/api/world.models';
import { InventoryDto } from '../../../../core/api/shop.models';
import { WorldClient } from '../../../../core/realtime/world-client';
import { HUBS, REALTIME_CHANNEL_FACTORY } from '../../../../core/realtime/realtime-channel';
import { GameManifestService } from '../../../../core/game/game-manifest';
import { AuthService } from '../../../../services/auth';
import { Veterinario } from '../veterinario/veterinario';
import { SkinWardrobe } from './panels/skin-wardrobe/skin-wardrobe';
import { HouseResident, HouseSide } from './panels/house-side/house-side';
import { FriendsDialog } from '../../../../shared/social/friends-dialog/friends-dialog';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { LoadingScreen } from '../../../../shared/loading-screen/loading-screen';
import { PlayerApi } from '../../../../core/api/player-api';
import { TAVERN_LOOK, TavernRooms } from './panels/tavern-rooms/tavern-rooms';
import { TavernChat, TavernFeedItem, CHAT_HISTORY } from './panels/tavern-chat/tavern-chat';
import { LayoutService } from '../../../../services/layout';
import { Biblioteca } from '../biblioteca/biblioteca';
import { Academia } from '../academia/academia';
import { Shopping, ShoppingTab } from '../shopping/shopping';
import { TavernApi } from '../../../../core/api/tavern-api';
import { ChatLine } from '../../../../core/api/world.models';
import { WorldEvents } from './world/world-events';
import { SCREENS, SOON } from './world/world-logic';
import type { PresenceEvent, WorldBridge, WorldGame } from './world/world-game';

export type WorldGameFactory = (parent: HTMLElement, bridge: WorldBridge) => Promise<WorldGame>;

export const WORLD_GAME_FACTORY = new InjectionToken<WorldGameFactory>('WORLD_GAME_FACTORY', {
  providedIn: 'root',
  factory: () => async (parent, bridge) => (await import('./world/world-game')).createWorldGame(parent, bridge)
});

// Telas de prédio: camada em tela cheia por cima do jogo (pausado), sem recarregar o Phaser.
export type WorldBuilding = 'biblioteca' | 'academia' | 'pets' | 'loja';
export const BUILDINGS: readonly WorldBuilding[] = ['biblioteca', 'academia', 'pets', 'loja'];

// Canal Geral da Taberna: a sala "geral" do histórico e o canal das mensagens do hub.
const GENERAL_THEME = 'geral';
export const GENERAL_CHANNEL = `taberna:${GENERAL_THEME}`;

// Perfil que não chega (API fora): erro com "Tentar de novo" em vez de "Abrindo o mapa…" para sempre.
export const PLAYER_TIMEOUT_MS = 10_000;

function withTimeout<T>(promise: Promise<T>, ms: number): Promise<T> {
  return new Promise<T>((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('O perfil não chegou a tempo.')), ms);
    promise.then(
      value => { clearTimeout(timer); resolve(value); },
      err => { clearTimeout(timer); reject(err); }
    );
  });
}

function hubMessage(err: unknown): string {
  return err instanceof Error && err.message ? err.message.replace(/^.*HubException: /, '') : 'Não deu para enviar agora.';
}

// Telas que abrem por cima do jogo, pelo "abre" dos pontos de interação.
export type WorldPanel = 'skins';

const PANEL_TITLES: Record<WorldPanel, string> = {
  skins: 'Guarda-roupa'
};

// Dono da casa aberta: nome (cabeçalho e coluna) e o pet que passeia por ela.
interface HouseHost {
  userId: string;
  name: string;
  pet: { asset: string; sad: boolean } | null;
}

// O mapa em Phaser dentro da tela, com o HUD e os painéis por cima. Só no navegador.
@Component({
  selector: 'app-mundo',
  standalone: true,
  imports: [SkinWardrobe, Veterinario, TavernRooms, TavernChat, HouseSide, FriendsDialog, PxIcon, Biblioteca, Academia, Shopping, LoadingScreen],
  host: { id: 'mundo', '(window:resize)': 'refit()', '(document:keydown.escape)': 'onEscape($event)' },
  templateUrl: './mundo.html',
  styleUrl: './mundo.css'
})
export class Mundo {
  private readonly auth = inject(AuthService);
  readonly player = this.auth.player;
  private readonly shopApi = inject(ShopApi);
  private readonly petApi = inject(PetApi);
  private readonly playerApi = inject(PlayerApi);
  private readonly manifest = inject(GameManifestService);
  private readonly events = inject(WorldEvents);
  private readonly createChannel = inject(REALTIME_CHANNEL_FACTORY);
  private readonly createGame = inject(WORLD_GAME_FACTORY);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  // Anfitrião da casa que o jogador está visitando (nulo: a própria casa).
  private visiting: string | null = null;

  private readonly host = viewChild.required<ElementRef<HTMLElement>>('game');

  readonly loading = signal(true);
  // Progresso real do preload do Phaser (0 a 1); nulo enquanto busca perfil e manifest.
  readonly progress = signal<number | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly prompt = signal<string | null>(null);
  readonly panel = signal<WorldPanel | null>(null);
  readonly building = signal<WorldBuilding | null>(null);
  readonly shopTab = signal<ShoppingTab>('skins');

  // Taberna: sala por tema e o chat dela.
  private readonly tavern = inject(TavernApi);
  readonly tavernTheme = signal('papo');
  readonly chatLines = signal<ChatLine[]>([]);
  // Canal Geral: todos que estão na Taberna, em qualquer sala.
  readonly generalLines = signal<ChatLine[]>([]);
  // Avisos de entrada e saída, misturados ao chat pela hora.
  private readonly notices = signal<{ id: string; text: string; at: number }[]>([]);
  // Quem está na sala (sem mim): nome, skin e hora de chegada, para o avatar do chat, a contagem e a lista da casa.
  readonly roomPlayers = signal<ReadonlyMap<string, { name: string; skin: string; joinedAt: string | null }>>(new Map());
  // Casa: dono, minha chegada e o pop-up Amigos.
  readonly houseHost = signal<HouseHost | null>(null);
  private readonly myJoinedAt = signal<string | null>(null);
  readonly friendsOpen = signal(false);
  readonly tavernError = signal<string | null>(null);
  readonly roomsRefresh = signal(0);
  private readonly layout = inject(LayoutService);
  readonly tavernLook = TAVERN_LOOK;

  // No mapa da Taberna, a tela vira salas | jogo | chat, sem a HUD.
  readonly tavernMode = computed(() => this.events.map() === 'taberna');
  // Na casa, o mesmo layout de três colunas.
  readonly houseMode = computed(() => this.events.map() === 'casa');
  readonly sideMode = computed(() => this.tavernMode() || this.houseMode());
  // Dentro de uma construção (qualquer mapa que não seja o mundo): o aviso "E" vai para o alto, longe da porta.
  readonly interior = computed(() => this.events.map() !== 'mundo');
  readonly isHouseOwner = computed(() => this.houseHost()?.userId === this.player()?.userId);
  readonly residents = computed<HouseResident[]>(() => {
    const me = this.player();
    const list: HouseResident[] = [...this.roomPlayers()].map(([userId, p]) => ({ userId, name: p.name, skin: p.skin, joinedAt: p.joinedAt }));
    if (me) list.push({ userId: me.userId, name: me.displayName, skin: me.skin, joinedAt: this.myJoinedAt() });
    return list;
  });
  readonly inHouseIds = computed(() => [...this.roomPlayers().keys()]);
  readonly tableName = computed(() => {
    const theme = this.tavernTheme();
    return { javascript: 'JavaScript', 'html-css': 'HTML e CSS', carreira: 'Carreira', papo: 'Papo livre' }[theme] ?? theme;
  });
  readonly roomCount = computed(() => this.roomPlayers().size + 1);
  readonly chatSkins = computed(() => {
    const map = new Map<string, string>();
    this.roomPlayers().forEach((p, id) => map.set(id, p.skin));
    const me = this.player();
    if (me?.skin) map.set(me.userId, me.skin);
    return map;
  });
  readonly feed = computed<TavernFeedItem[]>(() => {
    const lines = this.chatLines().map(line => ({ kind: 'line' as const, id: `l${line.id}`, at: Date.parse(line.createdAt), line }));
    const notices = this.notices().map(n => ({ kind: 'notice' as const, id: n.id, at: n.at, text: n.text }));
    return [...lines, ...notices].sort((a, b) => a.at - b.at).map(({ at: _at, ...item }) => item as TavernFeedItem);
  });
  readonly generalFeed = computed<TavernFeedItem[]>(() => this.generalLines().map(line => ({ kind: 'line' as const, id: `g${line.id}`, line })));
  readonly titles = PANEL_TITLES;

  private game: WorldGame | null = null;
  private destroyed = false;
  // Cada start() recebe um número; um start mais novo descarta o anterior que ainda estava carregando.
  private startRun = 0;
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly el = inject(ElementRef).nativeElement as HTMLElement;
  private noticeTimer: ReturnType<typeof setTimeout> | null = null;
  private resizeObserver: ResizeObserver | null = null;

  constructor() {
    this.destroyRef.onDestroy(() => {
      this.destroyed = true;
      if (this.noticeTimer) clearTimeout(this.noticeTimer);
      this.resizeObserver?.disconnect();
      this.game?.destroy();
      this.game = null;
    });

    // Entrou na Taberna ou numa casa: esconde a HUD e abre o chat da sala; saiu: devolve a HUD.
    effect(() => {
      const inTavern = this.tavernMode();
      const inHouse = this.houseMode();
      untracked(() => {
        if (inTavern || inHouse) {
          this.layout.hideHud();
          this.myJoinedAt.set(new Date().toISOString());
          if (inTavern) {
            this.loadChat();
            this.roomsRefresh.update(n => n + 1);
          } else {
            // O histórico da casa chega pelo hub, logo depois de entrar.
            this.chatLines.set([]);
            this.notices.set([]);
            this.tavernError.set(null);
            this.ensureHouseHost();
          }
        } else {
          this.layout.showHud();
          this.roomPlayers.set(new Map());
          this.friendsOpen.set(false);
        }
        // O jogo muda de coluna (ou volta à tela toda): ajusta ao tamanho novo depois do render.
        if (this.browser) afterNextRender(() => this.refit(), { injector: this.injector });
      });
    });
    this.destroyRef.onDestroy(() => this.layout.showHud());

    // Trocou de skin (no guarda-roupa ou na loja): o jogador troca de textura na hora.
    effect(() => {
      const skin = this.player()?.skin;
      if (skin) this.game?.changeSkin(skin);
    });

    if (isPlatformBrowser(inject(PLATFORM_ID))) {
      afterNextRender(() => {
        // O jogo acompanha o tamanho do contêiner (topo e HUD mudam a área), não o da janela.
        this.resizeObserver = new ResizeObserver(entries => {
          const box = entries[0]?.contentRect;
          if (box && box.width > 0 && box.height > 0) this.game?.resize(Math.floor(box.width), Math.floor(box.height));
        });
        this.resizeObserver.observe(this.host().nativeElement);

        // "Visitar" no inbox abre o mapa na casa do anfitrião (mesmo com o mapa já aberto).
        // "Ir ao Veterinário" chega com ?predio=pets e abre a tela do prédio por cima do mapa (&aba=animais no Shopping).
        const subscription = this.route.queryParamMap.subscribe(params => {
          const building = params.get('predio');
          if (building && (BUILDINGS as readonly string[]).includes(building)) {
            this.shopTab.set(params.get('aba') === 'animais' ? 'pets' : 'skins');
            this.building.set(building as WorldBuilding);
          } else if (!building && this.building()) {
            this.building.set(null);
          }
          const host = params.get('visitar');
          if (host && host !== this.visiting) {
            this.visiting = host;
            void this.start({ map: 'casa', spawn: 'entrada' });
          } else if (params.has('casa') && !host) {
            // "Trocar skin" no perfil: a própria casa, onde fica o guarda-roupa.
            this.visiting = null;
            void this.start({ map: 'casa', spawn: 'entrada' });
          } else if (this.startRun === 0) {
            // Primeira abertura (ou F5): uma vez só; mudar só o ?predio= não recria o jogo.
            void this.start();
          }
        });
        this.destroyRef.onDestroy(() => subscription.unsubscribe());
      });
    }
  }

  // Sala multiplayer de cada mapa: a Taberna e a casa (a minha ou a do anfitrião visitado).
  roomFor(map: string): string | null {
    if (map === 'taberna') return `taberna:${this.tavernTheme()}`;
    if (map === 'casa') return `casa:${this.visiting ?? this.player()?.userId}`;
    return null;
  }

  onInteract(abre: string): void {
    if ((BUILDINGS as readonly string[]).includes(abre)) {
      this.openBuilding(abre as WorldBuilding, 'skins');
      return;
    }
    if (abre in SCREENS) {
      void this.router.navigateByUrl(SCREENS[abre]);
      return;
    }
    if (abre === 'convidar') {
      if (this.isHouseOwner()) {
        this.friendsOpen.set(true);
      } else {
        this.showNotice('Só o dono convida para esta casa.');
        this.game?.resume();
      }
      return;
    }
    if (abre in PANEL_TITLES) {
      this.panel.set(abre as WorldPanel);
      return;
    }
    this.showNotice(`${SOON[abre] ?? abre}: em breve.`);
    this.game?.resume();
  }

  chooseTavern(theme: string): void {
    if (theme === this.tavernTheme()) return;
    this.tavernTheme.set(theme);
    this.game?.switchRoom(`taberna:${theme}`);
    this.roomPlayers.set(new Map());
    this.loadChat();
    this.roomsRefresh.update(n => n + 1);
  }

  leaveTavern(): void {
    this.game?.leave('mundo');
  }

  closeFriends(): void {
    if (!this.friendsOpen()) return;
    this.friendsOpen.set(false);
    this.backToGame();
  }

  // Dono da casa aberta: eu mesmo, ou o anfitrião visitado (nome e pet pelo perfil dele).
  private ensureHouseHost(): void {
    const me = this.player();
    if (!me) return;
    const hostId = this.visiting ?? me.userId;
    if (this.houseHost()?.userId === hostId) return;
    if (hostId === me.userId) {
      this.houseHost.set({ userId: hostId, name: me.displayName, pet: this.ownPet });
      return;
    }
    this.houseHost.set({ userId: hostId, name: '', pet: null });
    this.playerApi.friendProfile(hostId).subscribe({
      next: data => this.houseHost.set({ userId: hostId, name: data.profile.displayName,
        pet: data.profile.pet?.assetUrl ? { asset: data.profile.pet.assetUrl, sad: data.profile.pet.sad } : null }),
      error: () => undefined
    });
  }

  private ownPet: { asset: string; sad: boolean } | null = null;

  // "Levar comigo" no Veterinário: o novo pet passa a seguir o jogador no mapa na hora.
  onPetChanged(pet: { asset: string | null; sad: boolean }): void {
    this.ownPet = pet.asset ? { asset: pet.asset, sad: pet.sad } : null;
    const host = this.houseHost();
    if (host && host.userId === this.player()?.userId) this.houseHost.set({ ...host, pet: this.ownPet });
    this.game?.changePet(pet.asset, pet.sad);
  }

  onPresence(event: PresenceEvent): void {
    const next = new Map(event.kind === 'snapshot' ? [] : this.roomPlayers());
    for (const p of event.players) {
      if (event.kind === 'left') next.delete(p.userId);
      else next.set(p.userId, { name: p.displayName, skin: p.skin, joinedAt: p.joinedAt ?? null });
    }
    this.roomPlayers.set(next);
    if (event.kind !== 'snapshot') {
      const place = this.houseMode() ? 'casa' : 'sala';
      const verb = event.kind === 'joined' ? `entrou na ${place}` : `saiu da ${place}`;
      const now = Date.now();
      this.notices.update(list => [...list, ...event.players.map((p, i) => ({ id: `n${now}-${i}-${p.userId}`, text: `${p.displayName} ${verb}`, at: now }))].slice(-20));
      this.roomsRefresh.update(n => n + 1);
    }
  }

  sendChat(text: string): void {
    this.tavernError.set(null);
    this.game?.sendChat(text).catch((err: unknown) => this.tavernError.set(hubMessage(err)));
  }

  sendGeneralChat(text: string): void {
    this.tavernError.set(null);
    this.game?.sendGeneralChat(text).catch((err: unknown) => this.tavernError.set(hubMessage(err)));
  }

  private loadChat(): void {
    this.chatLines.set([]);
    this.notices.set([]);
    this.tavernError.set(null);
    this.tavern.chat(this.tavernTheme()).subscribe({ next: lines => this.chatLines.set(lines.slice(-CHAT_HISTORY)), error: () => undefined });
    this.tavern.chat(GENERAL_THEME).subscribe({ next: lines => this.generalLines.set(lines.slice(-CHAT_HISTORY)), error: () => undefined });
  }

  // "E: entrar na Biblioteca" vira "Entrar na Biblioteca".
  promptLabel(text: string): string {
    const label = text.replace(/^E:\s*/, '');
    return label.charAt(0).toUpperCase() + label.slice(1);
  }

  // "Ir ao Shopping" no Veterinário sem pets: troca de prédio direto na aba Animais.
  openShopPets(): void {
    this.openBuilding('loja', 'pets');
  }

  // O prédio aberto fica na URL (?predio=): o F5 reabre a mesma tela.
  private openBuilding(building: WorldBuilding, tab: ShoppingTab): void {
    this.shopTab.set(tab);
    this.building.set(building);
    this.setBuildingParam(building, tab);
  }

  private setBuildingParam(building: WorldBuilding | null, tab: ShoppingTab = 'skins'): void {
    const queryParams = { predio: building, aba: building === 'loja' && tab === 'pets' ? 'animais' : null };
    void this.router.navigate([], { relativeTo: this.route, queryParams, queryParamsHandling: 'merge', replaceUrl: true });
  }

  // "Voltar ao mapa": o jogador continua em frente ao balcão.
  closeBuilding(): void {
    this.building.set(null);
    this.setBuildingParam(null);
    this.backToGame();
  }

  // Esc fecha só a camada de cima: Amigos, depois o painel, depois a tela do prédio.
  onEscape(event: Event): void {
    // Pop-ups (Amigos, nome do pet, ...) usam o PxDialog, que fecha a si mesmo com o mesmo Esc.
    if (this.el.querySelector('app-px-dialog')) return;
    if (this.panel()) this.closePanel();
    else if (this.building()) this.closeBuilding();
    else return;
    event.preventDefault();
  }

  private backToGame(): void {
    this.game?.resume();
    if (this.browser) this.host().nativeElement.focus();
    this.refit();
  }

  // Reaplica o tamanho do contêiner depois que o layout muda (prédio fechado, painel, janela).
  refit(): void {
    if (!this.browser) return;
    requestAnimationFrame(() => {
      const box = this.host().nativeElement.getBoundingClientRect();
      // Escondido (ou ainda sem layout): mantém o tamanho atual.
      if (box.width > 0 && box.height > 0) this.game?.resize(Math.floor(box.width), Math.floor(box.height));
    });
  }

  closePanel(): void {
    this.panel.set(null);
    this.backToGame();
  }

  private async start(start: { map: string; spawn: string | null } | null = null): Promise<void> {
    this.game?.destroy();
    this.game = null;
    const run = ++this.startRun;
    const stale = () => this.destroyed || run !== this.startRun;
    this.loading.set(true);
    this.progress.set(null);
    this.error.set(null);
    // Só o fim do build() do mapa (bridge.ready) tira a tela de loading; um erro também.
    let handedOver = false;
    try {
      // Depois do F5 o perfil ainda está chegando: espera por ele (no máximo PLAYER_TIMEOUT_MS) em vez de dar erro.
      const player = this.auth.player() ?? (await withTimeout(this.auth.whenPlayer(), PLAYER_TIMEOUT_MS));
      if (stale()) return;
      if (!player) {
        this.error.set('Entre na sua conta para abrir o mapa.');
        return;
      }
      // Mapa e posição da última visita nesta aba (F5 dentro da Taberna ou da casa volta para lá).
      this.events.restore();

      // Inventário e pets só enfeitam o mapa (pet ao lado): se a API falhar, o mapa abre sem eles.
      const [manifest, inventory, pets] = await Promise.all([
        this.manifest.load(),
        firstValueFrom(this.shopApi.inventory()).catch((err: unknown) => {
          console.error('[mundo] inventário não carregou', err);
          return { items: [], equipped: [] } as unknown as InventoryDto;
        }),
        firstValueFrom(this.petApi.list()).catch((err: unknown) => {
          console.error('[mundo] pets não carregaram', err);
          return [] as PetDto[];
        })
      ]);
      const petSlot = inventory.equipped.find(e => e.slot === 'Pet');
      const petItem = inventory.items.find(i => i.item.id === petSlot?.itemId)?.item;
      const appearance: AvatarAppearanceDto = {
        skin: player.skin,
        pet: petItem?.assetUrl ?? null,
        petSad: pets.find(p => p.itemId === petSlot?.itemId)?.sad ?? false
      };
      this.ownPet = appearance.pet ? { asset: appearance.pet, sad: appearance.petSad } : null;
      // Visitando: o nome e o pet do anfitrião precisam estar prontos antes de o mapa montar a casa.
      const hostId = this.visiting;
      if (hostId && this.houseHost()?.userId !== hostId) {
        const data = await firstValueFrom(this.playerApi.friendProfile(hostId)).catch(() => null);
        this.houseHost.set({ userId: hostId, name: data?.profile.displayName ?? '',
          pet: data?.profile.pet?.assetUrl ? { asset: data.profile.pet.assetUrl, sad: data.profile.pet.sad } : null });
      }

      const bridge: WorldBridge = {
        blocked: () => this.building() !== null,
        me: { userId: player.userId, displayName: player.displayName },
        appearance,
        manifest,
        startMap: start?.map ?? this.events.map(),
        startSpawn: start?.spawn ?? null,
        prompt: text => this.prompt.set(text),
        interact: abre => this.onInteract(abre),
        mapChanged: map => {
          this.events.map.set(map);
          // Saiu da casa visitada: a próxima casa é a própria.
          if (map !== 'casa') this.visiting = null;
        },
        roomFor: map => this.roomFor(map),
        savePosition: (map, position) => this.events.savePosition(map, position),
        lastPosition: map => this.events.lastPosition(map),
        connectWorld: () => new WorldClient(this.createChannel(HUBS.world)),
        onError: message => this.showNotice(message),
        chat: line => {
          if (line.channel === GENERAL_CHANNEL) {
            this.generalLines.update(lines => (lines.some(l => l.id === line.id) ? lines : [...lines, line].slice(-CHAT_HISTORY)));
          } else if (line.channel === this.roomFor(this.events.map())) {
            this.chatLines.update(lines => (lines.some(l => l.id === line.id) ? lines : [...lines, line].slice(-CHAT_HISTORY)));
          }
        },
        history: lines => this.chatLines.set(lines.slice(-CHAT_HISTORY)),
        housePet: map => {
          if (map !== 'casa') return null;
          this.ensureHouseHost();
          return this.houseHost()?.pet ?? null;
        },
        presence: event => this.onPresence(event),
        progress: value => {
          if (!stale()) this.progress.set(Math.max(0, Math.min(1, value)));
        },
        ready: () => {
          if (!stale()) this.loading.set(false);
        },
        fatal: message => {
          if (stale()) return;
          this.game?.destroy();
          this.game = null;
          this.loading.set(false);
          this.error.set(`${message} Tente de novo.`);
        }
      };

      if (stale()) return;
      const game = await this.createGame(this.host().nativeElement, bridge);
      // A tela saiu (ou outro start começou) enquanto o Phaser carregava: este jogo não fica.
      if (stale()) {
        game.destroy();
        return;
      }
      this.game = game;
      handedOver = true;
      this.refit();
    } catch (err) {
      console.error('[mundo] o mapa não abriu', err);
      if (!stale()) this.error.set('Não foi possível abrir o mapa agora.');
    } finally {
      if (run === this.startRun && !handedOver) this.loading.set(false);
    }
  }

  // "Tentar de novo" no erro: recria o jogo do zero (perfil, manifest e mapa).
  retry(): void {
    void this.start();
  }

  private showNotice(text: string): void {
    this.notice.set(text);
    if (this.noticeTimer) clearTimeout(this.noticeTimer);
    this.noticeTimer = setTimeout(() => this.notice.set(null), 3500);
  }
}
