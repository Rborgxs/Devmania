import { DuelValidationResultDto, MatchStateDto, ReportReason } from '../api/duel.models';
import { RealtimeChannel } from './realtime-channel';

export class DuelClient {
  constructor(private readonly channel: RealtimeChannel) {}

  start(): Promise<void> {
    return this.channel.start();
  }

  stop(): Promise<void> {
    return this.channel.stop();
  }

  joinMatch(matchId: string): Promise<MatchStateDto> {
    return this.channel.invoke<MatchStateDto>('JoinMatch', matchId);
  }

  submit(matchId: string, code: string): Promise<void> {
    return this.channel.invoke('Submit', matchId, code);
  }

  // Testar: só os testes públicos, fora da fila; o resultado volta só para quem testou.
  test(matchId: string, code: string): Promise<DuelValidationResultDto> {
    return this.channel.invoke<DuelValidationResultDto>('Test', matchId, code);
  }

  saveDraft(matchId: string, code: string): Promise<void> {
    return this.channel.invoke('SaveDraft', matchId, code);
  }

  requestSkip(matchId: string): Promise<void> {
    return this.channel.invoke('RequestSkip', matchId);
  }

  answerSkip(matchId: string, accept: boolean): Promise<void> {
    return this.channel.invoke('AnswerSkip', matchId, accept);
  }

  forfeit(matchId: string): Promise<void> {
    return this.channel.invoke('Forfeit', matchId);
  }

  sendChat(matchId: string, text: string): Promise<void> {
    return this.channel.invoke('SendChat', matchId, text);
  }

  report(matchId: string, reason: ReportReason, comment: string | null): Promise<void> {
    return this.channel.invoke('Report', matchId, reason, comment);
  }

  on<T>(event: string, handler: (payload: T) => void): void {
    this.channel.on(event, handler);
  }

  onReconnecting(handler: () => void): void {
    this.channel.onReconnecting(handler);
  }

  onReconnected(handler: () => void): void {
    this.channel.onReconnected(handler);
  }

  onClose(handler: (error?: Error) => void): void {
    this.channel.onClose(handler);
  }
}
