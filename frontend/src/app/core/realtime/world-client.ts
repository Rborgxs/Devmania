import { TavernMoveDto, TavernPlayerDto, WorldDirection, WorldEvent } from '../api/world.models';
import { RealtimeChannel } from './realtime-channel';

/** Chamadas e eventos do WorldHub (só a Taberna é multiplayer, seção 13.1), tipados. */
export class WorldClient {
  constructor(private readonly channel: RealtimeChannel) {}

  start(): Promise<void> {
    return this.channel.start();
  }

  stop(): Promise<void> {
    return this.channel.stop();
  }

  /** Entra na Taberna e recebe quem já está lá. */
  joinTavern(x: number, y: number): Promise<TavernPlayerDto[]> {
    return this.channel.invoke<TavernPlayerDto[]>('JoinTavern', x, y);
  }

  move(x: number, y: number, direction: WorldDirection, moving: boolean): Promise<void> {
    return this.channel.invoke('Move', x, y, direction, moving);
  }

  leaveTavern(): Promise<void> {
    return this.channel.invoke('LeaveTavern');
  }

  onPlayerJoined(handler: (player: TavernPlayerDto) => void): void {
    this.channel.on(WorldEvent.PlayerJoined, handler);
  }

  onPlayerMoved(handler: (move: TavernMoveDto) => void): void {
    this.channel.on(WorldEvent.PlayerMoved, handler);
  }

  onPlayerLeft(handler: (left: { userId: string }) => void): void {
    this.channel.on(WorldEvent.PlayerLeft, handler);
  }
}
