import { GuildDuelChallenge, GuildDuelStarted } from '../api/guild.models';
import { ChatLine } from '../api/world.models';
import { RealtimeChannel } from './realtime-channel';

export class GuildClient {
  constructor(private readonly channel: RealtimeChannel) {}

  start(): Promise<void> {
    return this.channel.start();
  }

  stop(): Promise<void> {
    return this.channel.stop();
  }

  rejoin(): Promise<void> {
    return this.channel.invoke('Rejoin');
  }

  sendChat(text: string): Promise<void> {
    return this.channel.invoke('SendChat', text);
  }

  onChat(handler: (line: ChatLine) => void): void {
    this.channel.on('ChatMessage', handler);
  }

  onChanged(handler: () => void): void {
    this.channel.on('GuildChanged', handler);
  }

  onPresence(handler: () => void): void {
    this.channel.on('GuildPresence', handler);
  }

  onProgress(handler: () => void): void {
    this.channel.on('GuildProgress', handler);
  }

  onDuelChallenged(handler: (challenge: GuildDuelChallenge) => void): void {
    this.channel.on('DuelChallenged', handler);
  }

  onDuelStarted(handler: (started: GuildDuelStarted) => void): void {
    this.channel.on('DuelStarted', handler);
  }
}
