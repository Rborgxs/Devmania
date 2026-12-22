import { ChatLine, TavernMoveDto, TavernPlayerDto, WorldDirection, WorldEvent } from '../api/world.models';
import { RealtimeChannel } from './realtime-channel';

export class WorldClient {
  constructor(private readonly channel: RealtimeChannel) {}

  start(): Promise<void> {
    return this.channel.start();
  }

  stop(): Promise<void> {
    return this.channel.stop();
  }

  // Sala: "taberna:<tema>" ou "casa:<anfitrião>".
  joinRoom(room: string, x: number, y: number): Promise<TavernPlayerDto[]> {
    return this.channel.invoke<TavernPlayerDto[]>('JoinRoom', room, x, y);
  }

  move(x: number, y: number, direction: WorldDirection, moving: boolean): Promise<void> {
    return this.channel.invoke('Move', x, y, direction, moving);
  }

  // Chat da sala onde o jogador está: mesa da Taberna ou casa.
  sendChat(text: string): Promise<void> {
    return this.channel.invoke('SendChat', text);
  }

  // Canal Geral da Taberna: chega a quem está em qualquer sala dela.
  sendGeneralChat(text: string): Promise<void> {
    return this.channel.invoke('SendGeneralChat', text);
  }

  // Histórico do chat da casa (em memória no servidor); vazio fora de uma casa.
  roomChat(): Promise<ChatLine[]> {
    return this.channel.invoke<ChatLine[]>('RoomChat');
  }

  onChat(handler: (line: ChatLine) => void): void {
    this.channel.on(WorldEvent.ChatMessage, handler);
  }

  leaveRoom(): Promise<void> {
    return this.channel.invoke('LeaveRoom');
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
