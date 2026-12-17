import { GameMode, MatchFoundDto, MatchmakingEvent, QueueStatusDto } from '../api/duel.models';
import { RealtimeChannel } from './realtime-channel';

/** Chamadas e eventos do MatchmakingHub (seção 9.3), tipados. */
export class MatchmakingClient {
  constructor(private readonly channel: RealtimeChannel) {}

  start(): Promise<void> {
    return this.channel.start();
  }

  stop(): Promise<void> {
    return this.channel.stop();
  }

  enterQueue(mode: GameMode): Promise<void> {
    return this.channel.invoke('EnterQueue', mode);
  }

  leaveQueue(): Promise<void> {
    return this.channel.invoke('LeaveQueue');
  }

  onQueueStatus(handler: (status: QueueStatusDto) => void): void {
    this.channel.on(MatchmakingEvent.QueueStatus, handler);
  }

  onMatchFound(handler: (found: MatchFoundDto) => void): void {
    this.channel.on(MatchmakingEvent.MatchFound, handler);
  }

  onClose(handler: (error?: Error) => void): void {
    this.channel.onClose(handler);
  }
}
