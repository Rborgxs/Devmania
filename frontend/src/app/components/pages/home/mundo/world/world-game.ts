// Mapa top-down em Phaser 3, carregado só no navegador. Uma cena serve a todos os mapas.
import * as Phaser from 'phaser';
import { AvatarAppearanceDto, ChatLine, TavernPlayerDto, WorldDirection } from '../../../../../core/api/world.models';
import { WorldClient } from '../../../../../core/realtime/world-client';
import { GameManifest, Sheet, animFrames, findSheet } from '../../../../../core/game/game-manifest';
import { DOOR_REACH, knownMap, mapZoom, cameraBounds, IDLE_PAUSE_MS, Rect, TILE, Vector, assetUrl, directionOf, doorLabel, nearest, nextWaypoint, props, routePoints, velocityOf } from './world-logic';

export interface WorldBridge {
  me: { userId: string; displayName: string };
  appearance: AvatarAppearanceDto;
  manifest: GameManifest;
  startMap: string;
  // Spawn de chegada no primeiro mapa (a visita a uma casa entra pela porta).
  startSpawn: string | null;
  prompt(text: string | null): void;
  interact(abre: string): void;
  mapChanged(map: string): void;
  savePosition(map: string, position: Vector): void;
  lastPosition(map: string): Vector | null;
  // Sala multiplayer do mapa (taberna, casa:<anfitrião>) ou nula.
  roomFor(map: string): string | null;
  connectWorld(): WorldClient;
  onError(message: string): void;
  // Mensagem do chat da sala (Taberna).
  chat(line: ChatLine): void;
  // Quem está na sala: a lista ao entrar e cada entrada ou saída (chat e contagem da Taberna).
  presence?(event: PresenceEvent): void;
  // Histórico do chat da casa, logo depois de entrar.
  history?(lines: ChatLine[]): void;
  // Pet do dono que passeia pela casa (nulo fora de uma casa ou sem pet).
  housePet?(map: string): { asset: string; sad: boolean } | null;
  // Uma tela do Angular cobre o jogo (prédio aberto pelo inbox): o jogador não anda nem interage.
  blocked?(): boolean;
  // Falha que impede o mapa de montar (o .tmj não veio): o Angular mostra o erro com "Tentar de novo".
  fatal?(message: string): void;
  // Progresso real do loader (0 a 1): a tela de loading acompanha.
  progress?(value: number): void;
  // O mapa terminou de montar: a tela de loading sai.
  ready?(): void;
}

export interface PresencePlayer {
  userId: string;
  displayName: string;
  skin: string;
  joinedAt?: string;
}

export interface PresenceEvent {
  kind: 'snapshot' | 'joined' | 'left';
  players: PresencePlayer[];
}

export interface WorldGame {
  destroy(): void;
  changeSkin(id: string): void;
  // Pet que segue o jogador (null: nenhum), trocado na hora: "Levar comigo" no Veterinário.
  changePet(asset: string | null, sad: boolean): void;
  resume(): void;
  // Troca de sala sem sair do mapa (os temas da Taberna).
  switchRoom(room: string): void;
  sendChat(text: string): Promise<void>;
  // Canal Geral da Taberna (todas as salas).
  sendGeneralChat(text: string): Promise<void>;
  // Novo tamanho do contêiner, em px.
  resize(width: number, height: number): void;
  // Sai pela porta do mapa atual que leva a `destino` ("Sair da taberna").
  leave(destino: string): void;
}

const ZOOM = 3;
const MOVE_INTERVAL_MS = 100;
const ABOVE_DEPTH = 100000;
const BUBBLE_MS = 5000;
// Limite de caracteres do balão de fala (a mensagem inteira continua no chat).
export const BUBBLE_MAX_CHARS = 40;

export function createWorldGame(parent: HTMLElement, bridge: WorldBridge): WorldGame {
  const game = new Phaser.Game({
    type: Phaser.AUTO,
    parent,
    backgroundColor: '#000000',
    pixelArt: true,
    roundPixels: true,
    physics: { default: 'arcade', arcade: { gravity: { x: 0, y: 0 }, debug: false } },
    // Tamanho controlado só pelo Mundo (ResizeObserver do contêiner → resize()). O modo RESIZE do Phaser media o pai
    // sozinho e, na troca de layout (sair da casa ou da Taberna pela porta), deixava o canvas com o tamanho antigo.
    scale: { mode: Phaser.Scale.NONE, width: parent.clientWidth || 960, height: parent.clientHeight || 600 },
    scene: [new PreloadScene(bridge), new WorldScene(bridge)]
  });
  const world = () => game.scene.getScene('World') as WorldScene | null;
  return {
    destroy: () => game.destroy(true),
    changeSkin: id => world()?.changeSkin(id),
    changePet: (asset, sad) => world()?.changePet(asset, sad),
    resume: () => world()?.resume(),
    switchRoom: room => world()?.switchRoom(room),
    sendChat: text => world()?.sendChat(text) ?? Promise.reject(new Error('Sem sala.')),
    sendGeneralChat: text => world()?.sendGeneralChat(text) ?? Promise.reject(new Error('Sem sala.')),
    resize: (width, height) => {
      if (width <= 0 || height <= 0) return;
      game.scale.resize(width, height);
      world()?.fit(width, height);
    },
    leave: destino => world()?.leaveBy(destino)
  };
}

// ---------------------------------------------------------------- folhas e animações

const textureKey = (file: string) => `sheet:${file}`;

function animKey(sheet: Sheet, name: string, direction: WorldDirection = 'baixo'): string {
  return sheet.anims[name]?.rows ? `${sheet.id}:${name}:${direction}` : `${sheet.id}:${name}`;
}

function createAnimations(scene: Phaser.Scene, sheet: Sheet): void {
  for (const [name, anim] of Object.entries(sheet.anims)) {
    const directions: (WorldDirection | null)[] = anim.rows ? anim.rows : [null];
    for (const direction of directions) {
      const key = direction ? `${sheet.id}:${name}:${direction}` : `${sheet.id}:${name}`;
      if (scene.anims.exists(key)) continue;
      scene.anims.create({
        key,
        frames: animFrames(anim, direction ?? 'baixo').map(frame => ({ key: textureKey(anim.file), frame })),
        frameRate: anim.fps,
        repeat: -1,
        // Na pose de repouso, uma pausa entre os ciclos.
        repeatDelay: name === 'idle' ? IDLE_PAUSE_MS : 0
      });
    }
  }
}

function play(sprite: Phaser.GameObjects.Sprite, sheet: Sheet, name: string, direction: WorldDirection = 'baixo'): void {
  const chosen = sheet.anims[name] ? name : 'idle' in sheet.anims ? 'idle' : Object.keys(sheet.anims)[0];
  sprite.play(animKey(sheet, chosen, direction), true);
}

function addSheetSprite(scene: Phaser.Scene, sheet: Sheet, x: number, y: number): Phaser.GameObjects.Sprite {
  const first = Object.values(sheet.anims)[0];
  const sprite = scene.add.sprite(x, y, textureKey(first.file), 0).setOrigin(0.5, sheet.feet);
  if (sheet.scale) sprite.setScale(sheet.scale);
  return sprite;
}

const allSheets = (manifest: GameManifest) => [...manifest.skins, ...manifest.npcs, ...manifest.inimigos, ...manifest.pets, ...manifest.objects];

class PreloadScene extends Phaser.Scene {
  constructor(private readonly bridge: WorldBridge) {
    super('Preload');
  }

  preload(): void {
    for (const sheet of allSheets(this.bridge.manifest)) {
      for (const anim of Object.values(sheet.anims)) {
        const key = textureKey(anim.file);
        if (!this.textures.exists(key)) this.load.spritesheet(key, anim.file, { frameWidth: sheet.frameWidth, frameHeight: sheet.frameHeight });
      }
    }
    this.load.on(Phaser.Loader.Events.PROGRESS, (value: number) => this.bridge.progress?.(value * 0.8));
    // Uma arte que falhou não derruba o jogo: registra e avisa uma vez só.
    let warned = false;
    this.load.on(Phaser.Loader.Events.FILE_LOAD_ERROR, (file: Phaser.Loader.File) => {
      console.error('[mundo] arte não carregou:', file.src);
      if (!warned) this.bridge.onError('Algumas artes não carregaram. O mapa abre assim mesmo.');
      warned = true;
    });
  }

  create(): void {
    allSheets(this.bridge.manifest).forEach(sheet => createAnimations(this, sheet));
    this.scene.start('World', { map: this.bridge.startMap, spawn: this.bridge.startSpawn });
  }
}

// ---------------------------------------------------------------- objetos do .tmj

interface TiledObject {
  id: number;
  name: string;
  type: string;
  x: number;
  y: number;
  width: number;
  height: number;
  gid?: number;
  point?: boolean;
  polyline?: Vector[];
  properties?: { name: string; value: unknown }[];
}

interface TiledTileset {
  firstgid: number;
  name: string;
  image?: string;
  tiles?: { id: number; image?: string; animation?: { tileid: number; duration: number }[]; properties?: { name: string; value: unknown }[] }[];
}

interface TiledMap {
  width: number;
  height: number;
  layers: { name: string; type: string; objects?: TiledObject[] }[];
  tilesets: TiledTileset[];
}

interface Door { area: Rect; destino: string; spawn: string }
interface Interaction { area: Rect; abre: string; label: string; anchor: Vector; reach?: number; door?: Door }
interface Walker { sprite: Phaser.GameObjects.Sprite; sheet: Sheet; points: Vector[]; index: number; direction: WorldDirection }
interface AnimatedTile { tile: Phaser.Tilemaps.Tile; gids: number[]; durations: number[]; total: number }
interface PetFollower { sprite: Phaser.GameObjects.Sprite; sheet: Sheet; trail: Vector[]; direction: WorldDirection }
interface Other { sprite: Phaser.GameObjects.Sprite; label: Phaser.GameObjects.Text; sheet: Sheet; target: Vector; direction: WorldDirection; moving: boolean; pet: PetFollower | null }
interface Wanderer { sprite: Phaser.Physics.Arcade.Sprite; sheet: Sheet; target: Vector | null; restUntil: number; direction: WorldDirection }

class WorldScene extends Phaser.Scene {
  private mapId = 'mundo';
  private spawnName: string | null = null;
  private raw!: TiledMap;
  private player!: Phaser.Physics.Arcade.Sprite;
  private playerLabel!: Phaser.GameObjects.Text;
  private skin!: Sheet;
  private direction: WorldDirection = 'baixo';
  private pet: PetFollower | null = null;
  // Pet do dono passeando pela casa.
  private wanderer: Wanderer | null = null;
  private keys!: Record<'up' | 'down' | 'left' | 'right' | 'w' | 'a' | 's' | 'd' | 'e' | 'shift', Phaser.Input.Keyboard.Key>;
  private interactions: Interaction[] = [];
  private walkers: Walker[] = [];
  private animatedTiles: AnimatedTile[] = [];
  private hint!: Phaser.GameObjects.Container;
  private focused: Interaction | null = null;
  private frozen = false;
  private leaving = false;
  private ready = false;
  private mapSize = { width: 0, height: 0 };
  private world: WorldClient | null = null;
  private room: string | null = null;
  private others = new Map<string, Other>();
  // Balão com a última mensagem de cada jogador (inclusive a minha), por alguns segundos.
  private bubbles = new Map<string, { text: Phaser.GameObjects.Text; timer: Phaser.Time.TimerEvent }>();
  private lastSent = 0;
  private lastSentState = '';
  private saveTimer = 0;

  constructor(private readonly bridge: WorldBridge) {
    super('World');
  }

  init(data: { map?: string; spawn?: string | null }): void {
    this.mapId = knownMap(data.map) ? data.map! : 'mundo';
    this.spawnName = data.spawn ?? null;
    this.ready = false;
    this.leaving = false;
    this.frozen = false;
    this.interactions = [];
    this.walkers = [];
    this.animatedTiles = [];
    this.others.clear();
    this.focused = null;
    this.pet = null;
    this.wanderer = null;
  }

  preload(): void {
    const key = `map:${this.mapId}`;
    if (!this.cache.tilemap.exists(key)) this.load.tilemapTiledJSON(key, `/game/maps/${this.mapId}.tmj`);
    this.load.on(Phaser.Loader.Events.FILE_LOAD_ERROR, (file: Phaser.Loader.File) => console.error('[mundo] arquivo não carregou:', file.src));
  }

  create(): void {
    this.raw = this.cache.tilemap.get(`map:${this.mapId}`)?.data as TiledMap;
    if (!this.raw) {
      console.error(`[mundo] mapa ${this.mapId} não carregou (/game/maps/${this.mapId}.tmj).`);
      (this.bridge.fatal ?? this.bridge.onError)(`O mapa ${this.mapId} não carregou.`);
      return;
    }
    // Imagens dos tilesets e dos objetos soltos que ainda não foram carregadas.
    let pending = 0;
    for (const ts of this.raw.tilesets) {
      const images = ts.image ? [ts.image] : (ts.tiles ?? []).map(t => t.image).filter((i): i is string => !!i);
      for (const image of images) {
        const url = assetUrl(image);
        if (!this.textures.exists(`img:${url}`)) {
          this.load.image(`img:${url}`, url);
          pending++;
        }
      }
    }
    if (pending) {
      const onProgress = (value: number) => this.bridge.progress?.(0.8 + value * 0.2);
      this.load.on(Phaser.Loader.Events.PROGRESS, onProgress);
      this.load.once(Phaser.Loader.Events.COMPLETE, () => {
        this.load.off(Phaser.Loader.Events.PROGRESS, onProgress);
        this.build();
      });
      this.load.start();
    } else {
      this.build();
    }
  }

  private build(): void {
    const map = this.make.tilemap({ key: `map:${this.mapId}` });
    const tilesets = this.raw.tilesets
      .filter(ts => ts.image)
      .map(ts => map.addTilesetImage(ts.name, `img:${assetUrl(ts.image!)}`))
      .filter((ts): ts is Phaser.Tilemaps.Tileset => !!ts);

    // Tiles animados do Tiled (portas, fumaça, fogo): o Phaser não anima sozinho.
    const animatedGids = new Map<number, { gids: number[]; durations: number[] }>();
    for (const ts of this.raw.tilesets) {
      for (const tile of ts.tiles ?? []) {
        if (tile.animation?.length) {
          animatedGids.set(ts.firstgid + tile.id, {
            gids: tile.animation.map(f => ts.firstgid + f.tileid),
            durations: tile.animation.map(f => f.duration)
          });
        }
      }
    }

    const solids: Phaser.Tilemaps.TilemapLayer[] = [];
    map.layers.forEach((data, i) => {
      const layer = map.createLayer(data.name, tilesets, 0, 0);
      if (!layer) return;
      if (data.name.startsWith('Colisao')) {
        layer.setVisible(false);
        layer.setCollisionByProperty({ collides: true });
        solids.push(layer);
        return;
      }
      layer.setDepth(data.name.startsWith('Acima') ? ABOVE_DEPTH + i : -1000 + i);
      layer.forEachTile(tile => {
        const animation = animatedGids.get(tile.index);
        if (animation) this.animatedTiles.push({ tile, ...animation, total: animation.durations.reduce((a, b) => a + b, 0) });
      });
    });

    const objects = this.raw.layers.find(l => l.type === 'objectgroup')?.objects ?? [];
    const statics = this.physics.add.staticGroup();
    const spawns = new Map<string, Vector>();
    const routes = new Map(objects.filter(o => o.polyline).map(o => [o.name, routePoints(o)]));

    for (const object of objects) {
      const p = props(object);
      if (object.gid) this.placeImage(object, statics);
      else if (object.type === 'spawn') spawns.set(object.name, { x: object.x, y: object.y });
      else if (object.type === 'porta') {
        const door = { area: object, destino: p['destino'], spawn: p['spawn'] ?? 'entrada' };
        this.interactions.push({ area: object, abre: '', label: doorLabel(door.destino), anchor: { x: object.x + object.width / 2, y: object.y }, reach: DOOR_REACH, door });
      } else if (object.type === 'rotulo') this.placeLabel(object);
      else if (object.type === 'interativo') {
        this.interactions.push({ area: object, abre: p['abre'], label: object.name || p['abre'], anchor: { x: object.x + object.width / 2, y: object.y } });
      } else if (object.type === 'npc') this.placeNpc(object, p, routes, statics);
      else if (object.type === 'animado') this.placeAnimated(object, p);
    }

    // Jogador: a skin equipada, com a caixa de colisão só nos pés.
    const start = this.startPosition(spawns);
    this.skin = this.sheetOr(this.bridge.appearance.skin, 'cavaleiro-1', 'skins');
    this.player = this.physics.add.sprite(start.x, start.y, textureKey(this.skin.anims['idle'].file), 0);
    this.setupPlayerBody();
    play(this.player, this.skin, 'idle', this.direction);
    this.playerLabel = this.add.text(start.x, start.y, this.bridge.me.displayName, {
      fontFamily: 'Arial', fontSize: '24px', color: '#f4ead5', stroke: '#1d1a14', strokeThickness: 5
    }).setOrigin(0.5, 1).setScale(1 / ZOOM).setDepth(ABOVE_DEPTH * 2);
    solids.forEach(layer => this.physics.add.collider(this.player, layer));
    this.physics.add.collider(this.player, statics);
    // Na própria casa, o pet do dono passeia em vez de seguir.
    if (this.bridge.roomFor(this.mapId) !== `casa:${this.bridge.me.userId}`) this.placePet(start);
    this.placeHousePet(spawns, solids, statics);

    // Aviso "E" sobre o ponto de interação.
    const badge = this.add.rectangle(0, 0, 9, 9, 0x1d1a14, 0.9).setStrokeStyle(1, 0xecb158);
    const letter = this.add.text(0, 0, 'E', { fontFamily: 'Arial', fontSize: '21px', color: '#ecb158' }).setOrigin(0.5).setScale(1 / ZOOM);
    this.hint = this.add.container(0, 0, [badge, letter]).setDepth(ABOVE_DEPTH * 2).setVisible(false);

    const camera = this.cameras.main;
    this.mapSize = { width: map.widthInPixels, height: map.heightInPixels };
    camera.setZoom(ZOOM);
    camera.startFollow(this.player, true, 0.2, 0.2);
    camera.fadeIn(250);
    this.physics.world.setBounds(0, 0, map.widthInPixels, map.heightInPixels);
    this.player.setCollideWorldBounds(true);

    const K = Phaser.Input.Keyboard.KeyCodes;
    this.keys = this.input.keyboard!.addKeys({
      up: K.UP, down: K.DOWN, left: K.LEFT, right: K.RIGHT, w: K.W, a: K.A, s: K.S, d: K.D, e: K.E, shift: K.SHIFT
    }) as WorldScene['keys'];

    this.room = this.bridge.roomFor(this.mapId);
    if (this.room) void this.joinRoom(this.room);
    this.events.once(Phaser.Scenes.Events.SHUTDOWN, () => this.leaveRoom());
    this.bridge.mapChanged(this.mapId);
    this.ready = true;
    // Troca de mapa: a cena nova usa o tamanho atual do contêiner.
    this.fit(this.scale.width, this.scale.height);
    this.bridge.progress?.(1);
    this.bridge.ready?.();
  }

  private sheetOr(id: string | null | undefined, fallback: string, group: 'skins' | 'pets'): Sheet {
    const manifest = this.bridge.manifest;
    return (id ? findSheet(manifest, id) : undefined) ?? manifest[group].find(s => s.id === fallback) ?? manifest[group][0];
  }

  private setupPlayerBody(): void {
    const { frameWidth, frameHeight, feet } = this.skin;
    this.player.setOrigin(0.5, feet);
    const body = this.player.body as Phaser.Physics.Arcade.Body;
    body.setSize(12, 8);
    body.setOffset((frameWidth - 12) / 2, feet * frameHeight - 8);
  }

  private startPosition(spawns: Map<string, Vector>): Vector {
    if (this.spawnName && spawns.has(this.spawnName)) return spawns.get(this.spawnName)!;
    const saved = this.bridge.lastPosition(this.mapId);
    if (saved) return saved;
    return spawns.get('spawn') ?? spawns.get('entrada') ?? { x: (this.raw.width * TILE) / 2, y: (this.raw.height * TILE) / 2 };
  }

  private placeImage(object: TiledObject, statics: Phaser.Physics.Arcade.StaticGroup): void {
    const ts = [...this.raw.tilesets].reverse().find(t => t.firstgid <= object.gid!);
    const tile = ts?.tiles?.find(t => t.id === object.gid! - ts.firstgid);
    if (!tile?.image) return;
    const image = this.add.image(object.x, object.y, `img:${assetUrl(tile.image)}`).setOrigin(0, 1).setDepth(object.y);
    const base = Number(props(tile)['base'] ?? 0);
    if (base > 0) {
      const width = Math.min(image.width * 0.5, 20);
      statics.add(this.add.zone(object.x + image.width / 2, object.y - base / 2, width, base));
    }
  }

  private placeNpc(object: TiledObject, p: Record<string, string>, routes: Map<string, Vector[]>, statics: Phaser.Physics.Arcade.StaticGroup): void {
    const sheet = findSheet(this.bridge.manifest, p['id']);
    if (!sheet) return;
    const sprite = addSheetSprite(this, sheet, object.x, object.y).setDepth(object.y);
    const points = p['rota'] ? routes.get(p['rota']) ?? [] : [];
    if (points.length > 1) {
      this.walkers.push({ sprite, sheet, points, index: 1, direction: 'baixo' });
      play(sprite, sheet, 'walk');
    } else {
      play(sprite, sheet, p['anim'] ?? 'idle');
      statics.add(this.add.zone(object.x, object.y - 3, 12, 6));
    }
    if (p['abre']) {
      this.interactions.push({
        area: { x: object.x - 8, y: object.y - 16, width: 16, height: 16 },
        abre: p['abre'],
        label: object.name,
        anchor: { x: object.x, y: object.y - sheet.frameHeight * sheet.feet * 0.6 }
      });
    }
  }

  // Nome da construção sobre o telhado.
  private placeLabel(object: TiledObject): void {
    this.add.text(object.x, object.y, object.name, {
      fontFamily: 'Arial', fontSize: '30px', fontStyle: 'bold', color: '#ffd166', stroke: '#1d1a14', strokeThickness: 6
    }).setOrigin(0.5, 1).setScale(1 / ZOOM).setDepth(ABOVE_DEPTH * 2);
  }

  private placeAnimated(object: TiledObject, p: Record<string, string>): void {
    const sheet = findSheet(this.bridge.manifest, p['id']);
    if (!sheet) return;
    const sprite = addSheetSprite(this, sheet, object.x, object.y).setDepth(object.y + 1);
    play(sprite, sheet, p['anim'] ?? Object.keys(sheet.anims)[0]);
  }

  private placePet(start: Vector): void {
    const id = this.bridge.appearance.pet;
    const sheet = id ? findSheet(this.bridge.manifest, id) : undefined;
    if (!sheet) return;
    const sprite = addSheetSprite(this, sheet, start.x + 10, start.y + 4);
    if (this.bridge.appearance.petSad) sprite.setTint(0x8f8fb0);
    play(sprite, sheet, 'idle');
    this.pet = { sprite, sheet, trail: [], direction: 'baixo' };
  }

  private placeHousePet(spawns: Map<string, Vector>, solids: Phaser.Tilemaps.TilemapLayer[], statics: Phaser.Physics.Arcade.StaticGroup): void {
    const pet = this.bridge.housePet?.(this.mapId);
    const sheet = pet ? findSheet(this.bridge.manifest, pet.asset) : undefined;
    if (!pet || !sheet) return;
    const origin = spawns.get('entrada') ?? { x: (this.raw.width * TILE) / 2, y: (this.raw.height * TILE) / 2 };
    const sprite = this.physics.add.sprite(origin.x - 24, origin.y - 8, textureKey(sheet.anims['idle'].file), 0);
    sprite.setOrigin(0.5, sheet.feet);
    const body = sprite.body as Phaser.Physics.Arcade.Body;
    body.setSize(8, 6);
    body.setOffset((sheet.frameWidth - 8) / 2, sheet.feet * sheet.frameHeight - 6);
    sprite.setCollideWorldBounds(true);
    solids.forEach(layer => this.physics.add.collider(sprite, layer));
    this.physics.add.collider(sprite, statics);
    if (pet.sad) sprite.setTint(0x8f8fb0);
    play(sprite, sheet, 'idle');
    this.wanderer = { sprite, sheet, target: null, restUntil: 0, direction: 'baixo' };
  }

  // Anda até um ponto próximo, para um pouco e escolhe outro. Esbarrou numa parede: desiste do ponto.
  private wander(time: number): void {
    const w = this.wanderer;
    if (!w) return;
    const body = w.sprite.body as Phaser.Physics.Arcade.Body;
    if (!w.target) {
      body.setVelocity(0, 0);
      play(w.sprite, w.sheet, 'idle', w.direction);
      if (time >= w.restUntil) {
        const angle = Math.random() * Math.PI * 2;
        const distance = 16 + Math.random() * 40;
        w.target = { x: w.sprite.x + Math.cos(angle) * distance, y: w.sprite.y + Math.sin(angle) * distance };
      }
    } else {
      const dx = w.target.x - w.sprite.x, dy = w.target.y - w.sprite.y;
      const blocked = !body.blocked.none || !body.touching.none;
      if (Math.hypot(dx, dy) < 2 || blocked) {
        w.target = null;
        w.restUntil = time + 2000 + Math.random() * 2000;
      } else {
        const length = Math.hypot(dx, dy);
        body.setVelocity((dx / length) * 30, (dy / length) * 30);
        w.direction = directionOf({ x: dx, y: dy }, w.direction);
        play(w.sprite, w.sheet, 'walk', w.direction);
      }
    }
    w.sprite.setDepth(w.sprite.y);
  }

  changeSkin(id: string): void {
    this.bridge.appearance = { ...this.bridge.appearance, skin: id };
    if (!this.ready) return;
    this.skin = this.sheetOr(id, 'cavaleiro-1', 'skins');
    this.player.setTexture(textureKey(this.skin.anims['idle'].file), 0);
    this.setupPlayerBody();
    play(this.player, this.skin, 'idle', this.direction);
  }

  // Troca o pet que segue o jogador sem recarregar o mapa. Na própria casa o pet passeia sozinho (não segue).
  changePet(asset: string | null, sad: boolean): void {
    this.bridge.appearance = { ...this.bridge.appearance, pet: asset, petSad: sad };
    if (!this.ready) return;
    this.pet?.sprite.destroy();
    this.pet = null;
    if (this.bridge.roomFor(this.mapId) === `casa:${this.bridge.me.userId}`) return;
    this.placePet({ x: this.player.x, y: this.player.y });
  }

  resume(): void {
    this.frozen = false;
  }

  // Câmera do tamanho do contêiner, centrada no jogador (mapa menor que a tela fica no meio).
  fit(width: number, height: number): void {
    if (!this.ready || !this.player || width <= 0 || height <= 0) return;
    const camera = this.cameras.main;
    camera.setSize(width, height);
    const zoom = mapZoom(this.mapId, this.mapSize.width, this.mapSize.height, width, height, ZOOM);
    camera.setZoom(zoom);
    const bounds = cameraBounds(this.mapSize.width, this.mapSize.height, width, height, zoom);
    camera.setBounds(bounds.x, bounds.y, bounds.width, bounds.height);
    camera.centerOn(this.player.x, this.player.y);
    camera.startFollow(this.player, true, 0.2, 0.2);
  }

  override update(time: number, deltaMs: number): void {
    if (!this.ready) return;
    this.animateTiles(time);
    this.moveWalkers(deltaMs);
    this.syncOthers(deltaMs);
    this.wander(time);

    const k = this.keys;
    const velocity = this.frozen || this.leaving || this.bridge.blocked?.()
      ? { x: 0, y: 0 }
      : velocityOf({ up: k.up.isDown || k.w.isDown, down: k.down.isDown || k.s.isDown, left: k.left.isDown || k.a.isDown, right: k.right.isDown || k.d.isDown }, k.shift.isDown);
    this.player.setVelocity(velocity.x, velocity.y);
    const moving = velocity.x !== 0 || velocity.y !== 0;
    this.direction = directionOf(velocity, this.direction);
    play(this.player, this.skin, moving ? (k.shift.isDown ? 'run' : 'walk') : 'idle', this.direction);
    this.player.setDepth(this.player.y);
    this.playerLabel.setPosition(this.player.x, this.player.y - this.skin.frameHeight * (this.skin.feet - 0.25));
    this.placeBubble(this.bridge.me.userId, this.player.x, this.playerLabel.y);
    this.followPet(moving);

    const feet = { x: this.player.x, y: this.player.y };
    this.saveTimer += deltaMs;
    if (this.saveTimer > 500) {
      this.saveTimer = 0;
      this.bridge.savePosition(this.mapId, feet);
    }

    const target = this.frozen || this.leaving || this.bridge.blocked?.() ? null : nearest(feet, this.interactions);
    if (target !== this.focused) {
      this.focused = target;
      this.hint.setVisible(!!target);
      if (target) this.hint.setPosition(target.anchor.x, target.anchor.y - 8);
      this.bridge.prompt(target ? `E: ${target.label}` : null);
    }
    if (target?.door && Phaser.Input.Keyboard.JustDown(this.keys.e)) {
      this.hint.setVisible(false);
      this.focused = null;
      this.enter(target.door);
      return;
    }
    if (target && Phaser.Input.Keyboard.JustDown(this.keys.e)) {
      this.frozen = true;
      this.player.setVelocity(0, 0);
      this.hint.setVisible(false);
      this.focused = null;
      this.bridge.prompt(null);
      this.bridge.interact(target.abre);
    }

    this.sendTavernMove(deltaMs, moving);
  }

  private enter(door: Door): void {
    this.leaving = true;
    this.player.setVelocity(0, 0);
    this.bridge.prompt(null);
    this.cameras.main.fadeOut(250);
    this.cameras.main.once(Phaser.Cameras.Scene2D.Events.FADE_OUT_COMPLETE, () => this.scene.restart({ map: door.destino, spawn: door.spawn }));
  }

  private animateTiles(time: number): void {
    for (const anim of this.animatedTiles) {
      let t = time % anim.total;
      let i = 0;
      while (i < anim.durations.length - 1 && t >= anim.durations[i]) t -= anim.durations[i++];
      if (anim.tile.index !== anim.gids[i]) anim.tile.index = anim.gids[i];
    }
  }

  private moveWalkers(deltaMs: number): void {
    const step = (40 * deltaMs) / 1000;
    for (const walker of this.walkers) {
      const position = { x: walker.sprite.x, y: walker.sprite.y };
      walker.index = nextWaypoint(position, walker.points, walker.index);
      const target = walker.points[walker.index];
      const dx = target.x - position.x, dy = target.y - position.y;
      const length = Math.hypot(dx, dy) || 1;
      const vx = (dx / length) * Math.min(step, length), vy = (dy / length) * Math.min(step, length);
      walker.sprite.setPosition(position.x + vx, position.y + vy).setDepth(position.y + vy);
      walker.direction = directionOf({ x: vx, y: vy }, walker.direction);
      play(walker.sprite, walker.sheet, 'walk', walker.direction);
    }
  }

  private followPet(moving: boolean): void {
    if (this.pet) follow(this.pet, { x: this.player.x, y: this.player.y }, moving);
  }

  // ---------------------------------------------------------------- salas multiplayer (Taberna e casas)

  switchRoom(room: string): void {
    if (!this.ready || this.room === room) return;
    this.leaveRoom();
    this.room = room;
    void this.joinRoom(room);
  }

  sendChat(text: string): Promise<void> {
    return this.world ? this.world.sendChat(text) : Promise.reject(new Error('Sem sala.'));
  }

  sendGeneralChat(text: string): Promise<void> {
    return this.world ? this.world.sendGeneralChat(text) : Promise.reject(new Error('Sem sala.'));
  }

  private async joinRoom(room: string): Promise<void> {
    try {
      const world = this.bridge.connectWorld();
      this.world = world;
      world.onChat(line => {
        this.bridge.chat(line);
        // O Geral chega de todas as salas: balão só para o chat da sala.
        if (line.channel === this.room) this.showBubble(line.userId, line.text);
      });
      world.onPlayerJoined(player => {
        this.addOther(player);
        this.bridge.presence?.({ kind: 'joined', players: [presenceOf(player)] });
      });
      world.onPlayerMoved(move => {
        const other = this.others.get(move.userId);
        if (!other) return;
        other.target = { x: move.x * TILE, y: move.y * TILE };
        other.direction = move.direction;
        other.moving = move.moving;
      });
      world.onPlayerLeft(({ userId }) => {
        const other = this.others.get(userId);
        if (other) this.bridge.presence?.({ kind: 'left', players: [{ userId, displayName: other.label.text, skin: other.sheet.id }] });
        other?.sprite.destroy();
        other?.label.destroy();
        other?.pet?.sprite.destroy();
        this.others.delete(userId);
        this.clearBubble(userId);
      });
      await world.start();
      const present = await world.joinRoom(room, this.player.x / TILE, this.player.y / TILE);
      present.forEach(player => this.addOther(player));
      this.bridge.presence?.({ kind: 'snapshot', players: present.filter(p => p.userId !== this.bridge.me.userId).map(presenceOf) });
      if (room.startsWith('casa:')) this.bridge.history?.(await world.roomChat());
    } catch (err) {
      // O hub caiu: o jogador continua andando sozinho no mapa.
      console.error('[mundo] não conectou à sala', room, err);
      this.bridge.onError('Não foi possível conectar à sala agora. Os outros jogadores não vão aparecer.');
    }
  }

  private addOther(player: TavernPlayerDto): void {
    if (player.userId === this.bridge.me.userId || this.others.has(player.userId) || !this.sys.isActive()) return;
    const sheet = this.sheetOr(player.appearance.skin, 'cavaleiro-1', 'skins');
    const x = player.x * TILE, y = player.y * TILE;
    const sprite = addSheetSprite(this, sheet, x, y);
    const label = this.add.text(x, y, player.displayName, {
      fontFamily: 'Arial', fontSize: '24px', color: '#e9da9c', stroke: '#1d1a14', strokeThickness: 5
    }).setOrigin(0.5, 1).setScale(1 / ZOOM).setDepth(ABOVE_DEPTH * 2);
    // O pet do visitante segue o dono; o do dono, na casa dele, já está passeando.
    const petSheet = player.appearance.pet && this.room !== `casa:${player.userId}` ? findSheet(this.bridge.manifest, player.appearance.pet) : undefined;
    let pet: PetFollower | null = null;
    if (petSheet) {
      const petSprite = addSheetSprite(this, petSheet, x + 10, y + 4);
      if (player.appearance.petSad) petSprite.setTint(0x8f8fb0);
      play(petSprite, petSheet, 'idle');
      pet = { sprite: petSprite, sheet: petSheet, trail: [], direction: 'baixo' };
    }
    this.others.set(player.userId, { sprite, label, sheet, target: { x, y }, direction: player.direction, moving: player.moving, pet });
  }

  private syncOthers(deltaMs: number): void {
    const t = Math.min(1, deltaMs / 120);
    for (const [userId, other] of this.others) {
      const x = other.sprite.x + (other.target.x - other.sprite.x) * t;
      const y = other.sprite.y + (other.target.y - other.sprite.y) * t;
      other.sprite.setPosition(x, y).setDepth(y);
      other.label.setPosition(x, y - other.sheet.frameHeight * (other.sheet.feet - 0.25));
      this.placeBubble(userId, x, other.label.y);
      play(other.sprite, other.sheet, other.moving ? 'walk' : 'idle', other.direction);
      if (other.pet) follow(other.pet, { x, y }, Math.hypot(other.target.x - x, other.target.y - y) > 0.5 || other.moving);
    }
  }

  private sendTavernMove(deltaMs: number, moving: boolean): void {
    if (!this.world) return;
    this.lastSent += deltaMs;
    const x = this.player.x / TILE, y = this.player.y / TILE;
    const state = `${x.toFixed(2)}|${y.toFixed(2)}|${this.direction}|${moving}`;
    if (this.lastSent < MOVE_INTERVAL_MS || state === this.lastSentState) return;
    this.lastSent = 0;
    this.lastSentState = state;
    void this.world.move(x, y, this.direction, moving).catch(() => undefined);
  }

  leaveBy(destino: string): void {
    if (!this.ready || this.leaving) return;
    const door = this.interactions.find(i => i.door?.destino === destino)?.door;
    if (door) this.enter(door);
  }

  private showBubble(userId: string, message: string): void {
    if (!this.sys.isActive()) return;
    this.clearBubble(userId);
    // Balão curto: até BUBBLE_MAX_CHARS caracteres (o resto fica só no chat), quebrando em no máximo ~3 linhas.
    const short = message.length > BUBBLE_MAX_CHARS ? `${message.slice(0, BUBBLE_MAX_CHARS - 1).trimEnd()}…` : message;
    const text = this.add.text(0, 0, short, {
      fontFamily: 'MedievalSharp, serif', fontSize: '22px', color: '#2b1d12', backgroundColor: '#e9d8a6',
      padding: { x: 10, y: 6 }, wordWrap: { width: 200 }
    }).setOrigin(0.5, 1).setScale(1 / ZOOM).setDepth(ABOVE_DEPTH * 3);
    const timer = this.time.delayedCall(BUBBLE_MS, () => this.clearBubble(userId));
    this.bubbles.set(userId, { text, timer });
  }

  private placeBubble(userId: string, x: number, labelY: number): void {
    this.bubbles.get(userId)?.text.setPosition(x, labelY - 10 / ZOOM);
  }

  private clearBubble(userId: string): void {
    const bubble = this.bubbles.get(userId);
    if (!bubble) return;
    bubble.timer.remove(false);
    bubble.text.destroy();
    this.bubbles.delete(userId);
  }

  private leaveRoom(): void {
    this.bridge.prompt(null);
    const world = this.world;
    this.world = null;
    this.others.forEach(o => {
      o.sprite.destroy();
      o.label.destroy();
      o.pet?.sprite.destroy();
    });
    this.others.clear();
    [...this.bubbles.keys()].forEach(id => this.clearBubble(id));
    if (world) void world.leaveRoom().catch(() => undefined).finally(() => world.stop());
  }
}

function presenceOf(player: TavernPlayerDto): PresencePlayer {
  return { userId: player.userId, displayName: player.displayName, skin: player.appearance.skin, joinedAt: player.joinedAt };
}

// Pet seguindo o dono pelo rastro dos últimos passos.
function follow(pet: PetFollower, owner: Vector, moving: boolean): void {
  const { sprite, sheet, trail } = pet;
  if (moving) trail.push({ x: owner.x, y: owner.y });
  if (trail.length > 14) trail.shift();
  const target = trail[0] ?? { x: owner.x + 12, y: owner.y + 2 };
  const dx = target.x - sprite.x, dy = target.y - sprite.y;
  const walking = Math.hypot(dx, dy) > 0.5;
  pet.direction = directionOf({ x: dx, y: dy }, pet.direction);
  sprite.setPosition(target.x, target.y).setDepth(target.y);
  play(sprite, sheet, walking ? 'walk' : 'idle', pet.direction);
}
