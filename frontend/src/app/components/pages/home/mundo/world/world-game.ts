// Mapa em Phaser 3, carregado só no navegador. Arte que falta vira provisória no mesmo formato.
import * as Phaser from 'phaser';
import { AvatarAppearanceDto, TavernPlayerDto, WorldDirection } from '../../../../../core/api/world.models';
import { WorldClient } from '../../../../../core/realtime/world-client';
import { TILESET_COLUMNS, TILESET_ROWS, drawPetSheet, drawTileset } from './placeholder-art';
import { WorldSceneName } from './world-events';
import {
  DIRECTIONS,
  PET_FRAME,
  Rect,
  SKIN_FEET,
  SKIN_SCALE,
  SPEED_TILES_PER_SECOND,
  TILE_HEIGHT,
  TILE_WIDTH,
  Vector,
  animationFrames,
  directionOf,
  doorTarget,
  facesLeft,
  gridToScreen,
  keysToGrid,
  nearestDoor,
  tiledToGrid
} from './world-logic';

export interface WorldBridge {
  me: { userId: string; displayName: string };
  appearance: AvatarAppearanceDto;
  startScene: WorldSceneName;
  door(destino: string): void;
  // Texto do aviso perto de uma porta ("E: entrar na Oficina"), ou nulo.
  prompt(text: string | null): void;
  savePosition(scene: WorldSceneName, position: Vector): void;
  lastPosition(scene: WorldSceneName): Vector | null;
  connectWorld(): WorldClient;
  onError(message: string): void;
}

export interface WorldGame {
  destroy(): void;
}

const TILESET_KEY = 'tiles-mundo';
const SKIN_KEY = 'skin';
const MAPS: Record<WorldSceneName, string> = { World: 'map-mundo', Tavern: 'map-taberna' };
const MOVE_INTERVAL_MS = 100;

export function createWorldGame(parent: HTMLElement, bridge: WorldBridge): WorldGame {
  const game = new Phaser.Game({
    type: Phaser.AUTO,
    parent,
    backgroundColor: '#1d1a14',
    pixelArt: true,
    scale: { mode: Phaser.Scale.RESIZE, width: parent.clientWidth || 960, height: parent.clientHeight || 600 },
    scene: [new BootScene(bridge), new MapScene('World', bridge), new MapScene('Tavern', bridge)]
  });
  return { destroy: () => game.destroy(true) };
}

// ---------------------------------------------------------------- arte

function ensurePlaceholder(scene: Phaser.Scene, key: string): void {
  if (scene.textures.exists(key)) return;
  const isTiles = key === TILESET_KEY;
  const [width, height] = isTiles ? [TILESET_COLUMNS * 64, TILESET_ROWS * 64] : [PET_FRAME * 8, PET_FRAME * 8];
  const texture = scene.textures.createCanvas(key, width, height);
  if (!texture) return;
  const ctx = texture.getContext();
  if (isTiles) drawTileset(ctx);
  else drawPetSheet(ctx, Number(key.split('-')[1]));
  addGridFrames(texture, isTiles ? 64 : PET_FRAME, isTiles ? 64 : PET_FRAME, width, height);
  texture.refresh();
}

function addGridFrames(texture: Phaser.Textures.Texture, frameWidth: number, frameHeight: number, width: number, height: number): void {
  let index = 0;
  for (let y = 0; y + frameHeight <= height; y += frameHeight) {
    for (let x = 0; x + frameWidth <= width; x += frameWidth) {
      if (!texture.has(String(index))) texture.add(index, 0, x, y, frameWidth, frameHeight);
      index++;
    }
  }
}

/** Animações de uma folha: parado e andando em cada direção. */
function ensureAnimations(scene: Phaser.Scene, key: string): void {
  for (const direction of DIRECTIONS) {
    for (const walking of [false, true]) {
      const name = `${key}-${walking ? 'walk' : 'idle'}-${direction}`;
      if (scene.anims.exists(name)) continue;
      scene.anims.create({
        key: name,
        frames: animationFrames(direction, walking).map(frame => ({ key, frame })),
        frameRate: walking ? 10 : 4,
        repeat: -1
      });
    }
  }
}

// Carrega a folha do pet (ou desenha a provisória) e chama done.
function loadPet(scene: Phaser.Scene, appearance: AvatarAppearanceDto, done: () => void): void {
  if (!appearance.petItemId) {
    done();
    return;
  }
  const key = `pet-${appearance.petItemId}`;
  const finish = () => {
    ensurePlaceholder(scene, key);
    ensureAnimations(scene, key);
    done();
  };
  if (scene.textures.exists(key)) {
    finish();
    return;
  }
  scene.load.spritesheet(key, `assets/pets/${appearance.petItemId}.png`, { frameWidth: PET_FRAME, frameHeight: PET_FRAME });
  scene.load.once(Phaser.Loader.Events.COMPLETE, finish);
  scene.load.start();
}

// ---------------------------------------------------------------- personagem

// A skin do jogador, com sombra, nome, passo com balanço e o pet seguindo.
class Avatar {
  private readonly body: Phaser.GameObjects.Image;
  private readonly shadow: Phaser.GameObjects.Ellipse;
  private readonly label: Phaser.GameObjects.Text;
  private readonly pet: Phaser.GameObjects.Sprite | null;
  private readonly trail: Vector[] = [];
  private phase = 0;
  private clock = Math.random() * 1000;

  grid: Vector;
  direction: WorldDirection = 'SE';
  moving = false;

  constructor(
    private readonly scene: Phaser.Scene,
    private readonly origin: Vector,
    appearance: AvatarAppearanceDto,
    name: string,
    start: Vector
  ) {
    this.grid = { ...start };
    this.shadow = scene.add.ellipse(0, 0, 34, 12, 0x000000, 0.3);
    this.body = scene.add.image(0, 0, SKIN_KEY).setOrigin(0.485, SKIN_FEET).setScale(SKIN_SCALE);
    this.pet = appearance.petItemId ? scene.add.sprite(0, 0, `pet-${appearance.petItemId}`, 0).setOrigin(0.5, 1) : null;
    if (this.pet && appearance.petSad) this.pet.setTint(0x8f8fb0);
    this.label = scene.add
      .text(0, 0, name, { fontFamily: 'Arial', fontSize: '12px', color: '#f4ead5', stroke: '#1d1a14', strokeThickness: 3 })
      .setOrigin(0.5, 1);
    this.refresh(0);
  }

  get anchor(): Phaser.GameObjects.Image {
    return this.body;
  }

  update(grid: Vector, direction: WorldDirection, moving: boolean, deltaMs: number): void {
    this.grid = { ...grid };
    this.direction = direction;
    this.moving = moving;
    this.refresh(deltaMs);
  }

  private refresh(deltaMs: number): void {
    const screen = gridToScreen(this.grid, this.origin);
    this.clock += deltaMs;
    if (this.moving) this.phase += deltaMs * 0.016;
    else this.phase = 0;

    // Andando: sobe a cada passo, achata ao pisar e inclina um pouco. Parado: respira.
    const step = Math.abs(Math.sin(this.phase));
    const lift = this.moving ? step * 5 : 0;
    const squash = this.moving ? 1 - (1 - step) * 0.06 : 1 + Math.sin(this.clock * 0.003) * 0.015;
    const stretch = this.moving ? 1 + (1 - step) * 0.04 : 1;
    this.body
      .setPosition(screen.x, screen.y - lift)
      .setScale(SKIN_SCALE * stretch, SKIN_SCALE * squash)
      .setFlipX(facesLeft(this.direction))
      .setRotation(this.moving ? Math.sin(this.phase) * 0.05 : 0)
      .setDepth(screen.y);
    this.shadow.setPosition(screen.x, screen.y).setScale(1 - lift * 0.03).setDepth(screen.y - 0.5);
    this.label.setPosition(screen.x, screen.y - 76 - lift).setDepth(screen.y + 1);

    if (this.pet) {
      // O pet vai alguns passos atrás, onde o dono estava há ~12 quadros.
      if (deltaMs > 0 && this.moving) this.trail.push({ ...this.grid });
      if (this.trail.length > 12) this.trail.shift();
      const target = this.trail[0] ?? { x: this.grid.x + 0.6, y: this.grid.y + 0.6 };
      const petScreen = gridToScreen(target, this.origin);
      const petDirection = directionOf({ x: this.grid.x - target.x, y: this.grid.y - target.y }, this.direction);
      this.pet.setPosition(petScreen.x, petScreen.y).setDepth(petScreen.y);
      this.pet.play(`${this.pet.texture.key}-${this.moving ? 'walk' : 'idle'}-${petDirection}`, true);
    }
  }

  destroy(): void {
    this.body.destroy();
    this.shadow.destroy();
    this.label.destroy();
    this.pet?.destroy();
  }
}

// ---------------------------------------------------------------- cenas

class BootScene extends Phaser.Scene {
  constructor(private readonly bridge: WorldBridge) {
    super('Boot');
  }

  preload(): void {
    this.load.tilemapTiledJSON(MAPS.World, 'assets/world/maps/mundo.json');
    this.load.tilemapTiledJSON(MAPS.Tavern, 'assets/world/maps/taberna.json');
    this.load.image(TILESET_KEY, 'assets/world/tilesets/mundo.png');
    this.load.image(SKIN_KEY, 'assets/icons/mainavatar.png');
    // Arte ainda não entregue não é erro: vira provisória.
    this.load.on(Phaser.Loader.Events.FILE_LOAD_ERROR, (file: Phaser.Loader.File) => {
      if (file.key.startsWith('map-')) this.bridge.onError(`Mapa ${file.key} não encontrado.`);
    });
  }

  create(): void {
    ensurePlaceholder(this, TILESET_KEY);
    const tiles = this.textures.get(TILESET_KEY);
    addGridFrames(tiles, 64, 64, tiles.getSourceImage().width, tiles.getSourceImage().height);
    loadPet(this, this.bridge.appearance, () => this.scene.start(this.bridge.startScene));
  }
}

interface Door extends Rect {
  destino: string;
  rotulo: string;
}

class MapScene extends Phaser.Scene {
  private map!: Phaser.Tilemaps.Tilemap;
  private origin: Vector = { x: 0, y: 0 };
  private player!: Avatar;
  private doors: Door[] = [];
  private nearDoor: Door | null = null;
  private keys!: Record<'up' | 'down' | 'left' | 'right' | 'w' | 'a' | 's' | 'd' | 'e', Phaser.Input.Keyboard.Key>;

  // Taberna
  private world: WorldClient | null = null;
  private others = new Map<string, { avatar: Avatar; target: Vector }>();
  private lastSent = 0;
  private lastSentState = '';

  constructor(
    private readonly sceneName: WorldSceneName,
    private readonly bridge: WorldBridge
  ) {
    super(sceneName);
  }

  create(data: { from?: string }): void {
    this.doors = [];
    this.nearDoor = null;
    this.others.clear();
    this.map = this.make.tilemap({ key: MAPS[this.sceneName] });
    const tileset = this.map.addTilesetImage(this.map.tilesets[0]?.name ?? 'mundo', TILESET_KEY);
    if (!tileset) {
      this.bridge.onError('Tileset do mapa não encontrado.');
      return;
    }

    // A origem deixa o tile (0, altura−1), o mais à esquerda, encostado na borda.
    this.origin = { x: (this.map.height - 1) * (TILE_WIDTH / 2), y: TILE_HEIGHT };
    for (const name of ['chao', 'decoracao']) {
      this.map.createLayer(name, tileset, this.origin.x, this.origin.y)?.setDepth(name === 'chao' ? -2 : -1);
    }
    this.placeTallTiles('paredes');
    this.placeElevated();
    const spawn = this.readObjects();

    const start = this.startPosition(spawn, data?.from);
    this.player = new Avatar(this, this.origin, this.bridge.appearance, this.bridge.me.displayName, start);

    const width = (this.map.width + this.map.height) * (TILE_WIDTH / 2);
    const height = (this.map.width + this.map.height) * (TILE_HEIGHT / 2) + TILE_HEIGHT * 4;
    this.cameras.main.setBounds(0, -TILE_HEIGHT * 2, width, height);
    this.cameras.main.startFollow(this.player.anchor, true, 0.15, 0.15);

    const keyboard = this.input.keyboard!;
    const K = Phaser.Input.Keyboard.KeyCodes;
    this.keys = keyboard.addKeys({ up: K.UP, down: K.DOWN, left: K.LEFT, right: K.RIGHT, w: K.W, a: K.A, s: K.S, d: K.D, e: K.E }) as MapScene['keys'];

    if (this.sceneName === 'Tavern') void this.joinTavern(start);
    this.events.once(Phaser.Scenes.Events.SHUTDOWN, () => this.leave());
  }

  override update(_time: number, deltaMs: number): void {
    if (!this.player) return;
    const delta = keysToGrid({
      up: this.keys.up.isDown || this.keys.w.isDown,
      down: this.keys.down.isDown || this.keys.s.isDown,
      left: this.keys.left.isDown || this.keys.a.isDown,
      right: this.keys.right.isDown || this.keys.d.isDown
    });
    const moving = delta.x !== 0 || delta.y !== 0;
    const step = (SPEED_TILES_PER_SECOND * deltaMs) / 1000;
    const next = { ...this.player.grid };
    // Um eixo de cada vez: o personagem desliza junto à parede em vez de travar.
    if (!this.blocked(next.x + delta.x * step, next.y)) next.x += delta.x * step;
    if (!this.blocked(next.x, next.y + delta.y * step)) next.y += delta.y * step;
    this.player.update(next, directionOf(delta, this.player.direction), moving, deltaMs);

    this.bridge.savePosition(this.sceneName, next);
    this.checkDoors(next);
    if (this.nearDoor && Phaser.Input.Keyboard.JustDown(this.keys.e)) this.enter(this.nearDoor);
    this.syncTavern(deltaMs);
  }

  /** Fora do mapa ou num tile da camada "colisao". */
  private blocked(x: number, y: number): boolean {
    const tx = Math.floor(x);
    const ty = Math.floor(y);
    if (tx < 0 || ty < 0 || tx >= this.map.width || ty >= this.map.height) return true;
    const layer = this.map.getLayer('colisao');
    return !!layer && layer.data[ty][tx].index > 0;
  }

  private checkDoors(position: Vector): void {
    const door = nearestDoor(position, this.doors);
    if (door === this.nearDoor) return;
    this.nearDoor = door;
    this.bridge.prompt(door ? (door.destino === 'mundo' ? 'E: sair' : `E: entrar em ${door.rotulo}`) : null);
  }

  private enter(door: Door): void {
    const target = doorTarget(door.destino);
    if (target?.kind === 'scene') {
      this.bridge.prompt(null);
      this.scene.start(target.scene, { from: this.sceneName === 'Tavern' ? 'taberna' : 'mundo' });
      return;
    }
    this.bridge.door(door.destino);
  }

  /** Volta para onde estava; ao sair da Taberna, aparece na frente da porta dela. */
  private startPosition(spawn: Vector, from?: string): Vector {
    if (from === 'taberna') {
      const tavernDoor = this.doors.find(d => d.destino === 'taberna');
      if (tavernDoor) return { x: tavernDoor.x + tavernDoor.width / 2, y: tavernDoor.y + tavernDoor.height + 1.4 };
    }
    if (from === 'mundo') return spawn;
    return this.bridge.lastPosition(this.sceneName) ?? spawn;
  }

  /** Spawn e portas da camada "objetos" (posições do Tiled em pixels de tile). */
  private readObjects(): Vector {
    let spawn: Vector = { x: this.map.width / 2, y: this.map.height / 2 };
    for (const object of this.map.getObjectLayer('objetos')?.objects ?? []) {
      const position = tiledToGrid(object.x ?? 0, object.y ?? 0, this.map.tileHeight);
      if (object.type === 'spawn' || object.name === 'spawn') {
        spawn = position;
        continue;
      }
      if (object.type !== 'porta') continue;
      const destino = (object.properties as { name: string; value: unknown }[] | undefined)?.find(p => p.name === 'destino')?.value;
      if (typeof destino !== 'string') continue;
      const size = tiledToGrid(object.width ?? 0, object.height ?? 0, this.map.tileHeight);
      const door: Door = { ...position, width: size.x, height: size.y, destino, rotulo: object.name || destino };
      this.doors.push(door);
      const label = gridToScreen({ x: door.x + door.width / 2, y: door.y + door.height / 2 }, this.origin);
      this.add
        .text(label.x, label.y - 40, object.name || destino, {
          fontFamily: 'Arial', fontSize: '13px', color: '#ffd166', stroke: '#1d1a14', strokeThickness: 4
        })
        .setOrigin(0.5, 1)
        .setDepth(100000);
    }
    return spawn;
  }

  /** Paredes e construções: um sprite por tile, ordenado pela altura (o personagem passa atrás). */
  private placeTallTiles(layerName: string): void {
    const layer = this.map.getLayer(layerName);
    if (!layer) return;
    const firstGid = this.map.tilesets[0]?.firstgid ?? 1;
    for (const row of layer.data) {
      for (const tile of row) {
        if (tile.index <= 0) continue;
        const base = gridToScreen({ x: tile.x + 0.5, y: tile.y + 0.5 }, this.origin);
        // O losango da base ocupa a metade de baixo do tile de 64×64: o centro dele fica a 3/4 da altura.
        this.add.image(base.x, base.y, TILESET_KEY, tile.index - firstGid).setOrigin(0.5, 0.75).setDepth(base.y);
      }
    }
  }

  /** Objetos de tile da camada "elevados" (árvores, mesas): base no ponto do objeto, ordenados com o personagem. */
  private placeElevated(): void {
    const firstGid = this.map.tilesets[0]?.firstgid ?? 1;
    for (const object of this.map.getObjectLayer('elevados')?.objects ?? []) {
      if (!object.gid) continue;
      const base = gridToScreen(tiledToGrid(object.x ?? 0, object.y ?? 0, this.map.tileHeight), this.origin);
      this.add.image(base.x, base.y, TILESET_KEY, object.gid - firstGid).setOrigin(0.5, 1).setDepth(base.y);
    }
  }

  // ---------------------------------------------------------------- Taberna (multiplayer)

  private async joinTavern(start: Vector): Promise<void> {
    try {
      const world = this.bridge.connectWorld();
      this.world = world;
      world.onPlayerJoined(player => this.addOther(player));
      world.onPlayerMoved(move => {
        const other = this.others.get(move.userId);
        if (!other) return;
        other.target = { x: move.x, y: move.y };
        other.avatar.direction = move.direction;
        other.avatar.moving = move.moving;
      });
      world.onPlayerLeft(({ userId }) => {
        this.others.get(userId)?.avatar.destroy();
        this.others.delete(userId);
      });
      await world.start();
      const present = await world.joinTavern(start.x, start.y);
      present.forEach(player => this.addOther(player));
    } catch {
      this.bridge.onError('Não foi possível entrar na Taberna agora. Os outros jogadores não vão aparecer.');
    }
  }

  private addOther(player: TavernPlayerDto): void {
    if (player.userId === this.bridge.me.userId || this.others.has(player.userId) || !this.sys.isActive()) return;
    loadPet(this, player.appearance, () => {
      if (!this.sys.isActive() || this.others.has(player.userId)) return;
      const avatar = new Avatar(this, this.origin, player.appearance, player.displayName, { x: player.x, y: player.y });
      avatar.direction = player.direction;
      this.others.set(player.userId, { avatar, target: { x: player.x, y: player.y } });
    });
  }

  /** Manda a posição até 10 vezes por segundo, só quando mudou; e anda os outros suavemente até a última posição. */
  private syncTavern(deltaMs: number): void {
    if (this.sceneName !== 'Tavern') return;
    for (const { avatar, target } of this.others.values()) {
      const t = Math.min(1, deltaMs / 120);
      const next = { x: avatar.grid.x + (target.x - avatar.grid.x) * t, y: avatar.grid.y + (target.y - avatar.grid.y) * t };
      avatar.update(next, avatar.direction, avatar.moving, deltaMs);
    }

    if (!this.world) return;
    this.lastSent += deltaMs;
    const { grid, direction, moving } = this.player;
    const state = `${grid.x.toFixed(2)}|${grid.y.toFixed(2)}|${direction}|${moving}`;
    if (this.lastSent < MOVE_INTERVAL_MS || state === this.lastSentState) return;
    this.lastSent = 0;
    this.lastSentState = state;
    void this.world.move(grid.x, grid.y, direction, moving).catch(() => undefined);
  }

  private leave(): void {
    this.bridge.prompt(null);
    const world = this.world;
    this.world = null;
    this.others.forEach(o => o.avatar.destroy());
    this.others.clear();
    if (world) void world.leaveTavern().catch(() => undefined).finally(() => world.stop());
  }
}
