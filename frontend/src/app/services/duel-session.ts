import { Injectable, OnDestroy, computed, inject, signal } from '@angular/core';
import { Subject, firstValueFrom } from 'rxjs';
import { DuelApi } from '../core/api/duel-api';
import {
  ChatMessageDto,
  DuelEvent,
  DuelPlayerDto,
  DuelProblemView,
  DuelValidationResultDto,
  FixProgressEvent,
  OpponentProgressEvent,
  FixRoundView,
  GameMode,
  MatchKind,
  MatchEndReason,
  MatchRewardDto,
  DuelResultKind,
  MatchStateDto,
  MatchSummaryDto,
  MentorMessageEvent,
  ValidationDiscardedEvent,
  OpponentDisconnectedEvent,
  PlayerRefEvent,
  ProblemChangeReason,
  ReportReason,
  RoundEvent,
  RoundStartedDto,
  RoundWonEvent,
  Score,
  SkipAnsweredEvent,
  SkipExpiredEvent,
  SkipRequestDto,
  SpectateSnapshotEvent,
  StyleRoundView,
  StyleScoresEvent,
  StyleSubmittedEvent,
  ValidationFinishedEvent,
  ValidationQueuedEvent
} from '../core/api/duel.models';
import { League } from '../core/api/api.models';
import { DuelClient } from '../core/realtime/duel-client';
import { HUBS, REALTIME_CHANNEL_FACTORY, hubErrorMessage } from '../core/realtime/realtime-channel';
import { AuthService } from './auth';
import { WalletService } from './wallet';

export const SKIP_AVAILABLE_AFTER_MS = 30_000;
export const MAX_CHAT_LENGTH = 200;
export const DRAFT_INTERVAL_MS = 3_000;

export const STYLE_STARTER = `<!DOCTYPE html>
<html>
<head>
  <style>
    body { margin: 0; font-family: Arial, sans-serif; }
  </style>
</head>
<body>

</body>
</html>
`;

export type ConnectionState = 'connecting' | 'connected' | 'reconnecting' | 'lost';

export type MySubmission =
  | { kind: 'idle' }
  | { kind: 'queued'; position: number }
  | { kind: 'validating' }
  | { kind: 'result'; result: DuelValidationResultDto }
  | { kind: 'discarded'; message: string };

export interface Notice {
  id: number;
  tone: 'info' | 'success' | 'warning' | 'error';
  text: string;
}

export type DuelVisualEvent =
  | { type: 'clash'; round: number }
  | { type: 'problemSwap'; reason: ProblemChangeReason }
  | { type: 'roundResult'; round: number; youWon: boolean }
  | { type: 'matchEnd'; reason: MatchEndReason; result: DuelResultKind };

@Injectable()
export class DuelSession implements OnDestroy {
  private readonly createChannel = inject(REALTIME_CHANNEL_FACTORY);
  private readonly api = inject(DuelApi);
  private readonly auth = inject(AuthService);
  private readonly wallet = inject(WalletService);

  // ---------- Estado da partida ----------
  readonly matchId = signal<string | null>(null);
  readonly kind = signal<MatchKind>('Ranked');
  readonly mode = signal<GameMode>('Fit');
  readonly league = signal<League>('Madeira');
  readonly backgroundId = signal('madeira');
  readonly you = signal<string | null>(null);
  readonly round = signal(1);
  readonly maxRounds = signal(3);
  readonly players = signal<DuelPlayerDto[]>([]);
  readonly problem = signal<DuelProblemView | null>(null);
  readonly fix = signal<FixRoundView | null>(null);
  readonly style = signal<StyleRoundView | null>(null);
  readonly spectateHtml = signal<string | null>(null);
  readonly styleScores = signal<StyleScoresEvent | null>(null);
  readonly styleEvaluating = signal(false);
  readonly roundStartedAt = signal<number | null>(null);
  readonly roundDeadline = signal<number | null>(null);
  readonly skipRequest = signal<SkipRequestDto | null>(null);
  readonly chat = signal<ChatMessageDto[]>([]);
  readonly mentor = signal<MentorMessageEvent[]>([]);
  readonly finished = signal(false);
  readonly reward = signal<MatchRewardDto | null>(null);
  readonly summary = signal<MatchSummaryDto | null>(null);

  // ---------- Fila de validação ----------
  readonly waiting = signal<string[]>([]);
  readonly validating = signal<string | null>(null);
  readonly mySubmission = signal<MySubmission>({ kind: 'idle' });

  // ---------- Testar e o progresso do oponente ----------
  readonly testing = signal(false);
  readonly lastTest = signal<DuelValidationResultDto | null>(null);
  // Código que o último Testar rodou: o Enviar só libera com o teste passando neste mesmo código.
  readonly testedCode = signal<string | null>(null);
  // O Output mostra o que veio por último: o Testar ou o Enviar.
  readonly lastOutput = signal<'test' | 'submit' | null>(null);
  readonly lastOutputAt = signal<string | null>(null);
  readonly opponentProgress = signal<{ passed: number; total: number } | null>(null);
  readonly reported = signal(false);

  // ---------- Conexão ----------
  readonly connection = signal<ConnectionState>('connecting');
  readonly opponentGraceUntil = signal<number | null>(null);
  readonly fatalError = signal<string | null>(null);
  readonly notices = signal<Notice[]>([]);

  // ---------- Editor ----------
  readonly code = signal('');
  readonly files = signal<Record<string, string>>({});
  readonly activeFile = signal<string | null>(null);
  readonly codeVersion = signal(0);

  // ---------- Relógio ----------
  readonly nowMs = signal(Date.now());
  private offsetMs = 0;

  readonly visualEvents = new Subject<DuelVisualEvent>();

  readonly me = computed(() => this.players().find(p => p.userId === this.you()) ?? null);
  readonly opponent = computed(() => this.players().find(p => p.userId !== this.you()) ?? null);
  readonly isPlacement = computed(() => this.kind() === 'Placement');
  readonly isFix = computed(() => this.mode() === 'Fix');
  readonly isStyle = computed(() => this.mode() === 'Style');
  readonly editorLanguage = computed(() => (this.isStyle() ? 'html' : 'javascript'));
  readonly fixTotal = computed(() => this.fix()?.totalBugs ?? 0);
  readonly filePaths = computed(() => Object.keys(this.files()).sort());

  readonly editorValue = computed(() => {
    if (!this.isFix()) return this.code();
    const active = this.activeFile();
    return active ? (this.files()[active] ?? '') : '';
  });
  readonly serverNowMs = computed(() => this.nowMs() + this.offsetMs);

  readonly remainingMs = computed(() => {
    const deadline = this.roundDeadline();
    return deadline === null ? null : Math.max(0, deadline - this.serverNowMs());
  });

  readonly opponentGraceLeftMs = computed(() => {
    const until = this.opponentGraceUntil();
    return until === null ? null : Math.max(0, until - this.serverNowMs());
  });

  readonly skipLeftMs = computed(() => {
    const request = this.skipRequest();
    return request ? Math.max(0, Date.parse(request.expiresAt) - this.serverNowMs()) : null;
  });

  readonly skipUnlocksInMs = computed(() => {
    const started = this.roundStartedAt();
    return started === null ? null : Math.max(0, started + SKIP_AVAILABLE_AFTER_MS - this.serverNowMs());
  });

  // Por que o Enviar está desligado (nulo: pode enviar). No Fit e no Fix, só depois de passar no Testar com o código atual.
  readonly submitBlock = computed<string | null>(() => {
    if (!this.isLive() || (this.remainingMs() ?? 0) <= 0) return 'A rodada não está aberta.';
    if (this.isStyle()) {
      if (this.me()?.styleSubmitted) return 'Você já entregou esta tela.';
      return this.styleEvaluating() ? 'Aguardando a avaliação.' : null;
    }
    const state = this.mySubmission().kind;
    if (state === 'queued' || state === 'validating') return 'Aguardando a validação.';
    if (this.testing()) return 'Testando...';
    if (!this.lastTest()?.passed || this.testedCode() === null) return 'Rode Testar e passe nos testes públicos.';
    if (this.testedCode() !== this.code()) return 'O código mudou desde o último teste.';
    return null;
  });

  readonly canSubmit = computed(() => this.submitBlock() === null);

  readonly canRequestSkip = computed(
    () =>
      this.isLive() &&
      this.kind() !== 'Placement' &&
      (this.me()?.skipsLeft ?? 0) > 0 &&
      this.skipRequest() === null &&
      this.skipUnlocksInMs() === 0
  );

  readonly mustAnswerSkip = computed(() => {
    const request = this.skipRequest();
    return request !== null && request.requestedBy !== this.you();
  });

  readonly isLive = computed(
    () =>
      this.connection() === 'connected' &&
      !this.finished() &&
      (this.problem() !== null || this.fix() !== null || this.style() !== null)
  );

  private client: DuelClient | null = null;
  private clockTimer: ReturnType<typeof setInterval> | null = null;
  private draftTimer: ReturnType<typeof setInterval> | null = null;
  private lastSavedDraft = '';
  private noticeId = 0;
  private destroyed = false;

  async connect(matchId: string): Promise<void> {
    this.matchId.set(matchId);
    this.connection.set('connecting');

    const client = new DuelClient(this.createChannel(HUBS.duel));
    this.client = client;
    this.registerHandlers(client);

    this.clockTimer = setInterval(() => this.nowMs.set(Date.now()), 250);
    this.draftTimer = setInterval(() => void this.flushDraft(), DRAFT_INTERVAL_MS);

    try {
      await client.start();
      await this.join();
    } catch (error) {
      await this.handleJoinFailure(error);
    }
  }

  async retryConnection(): Promise<void> {
    const matchId = this.matchId();
    if (!matchId) return;
    await this.teardown();
    this.destroyed = false;
    await this.connect(matchId);
  }

  updateCode(code: string): void {
    if (!this.isFix()) {
      this.code.set(code);
      return;
    }
    const active = this.activeFile();
    if (!active) return;
    this.files.update(files => ({ ...files, [active]: code }));
    this.code.set(JSON.stringify(this.files()));
  }

  selectFile(path: string): void {
    if (!(path in this.files()) || path === this.activeFile()) return;
    this.activeFile.set(path);
    this.codeVersion.update(v => v + 1);
  }

  async submit(): Promise<void> {
    if (!this.canSubmit()) return;
    if (this.isStyle()) {
      // Entrega final (a confirmação fica na tela): o evento StyleSubmitted marca o envio.
      await this.act(c => c.submit(this.matchId()!, this.code()));
      return;
    }
    this.lastOutput.set('submit');
    this.lastOutputAt.set(clock());
    if (this.isFix()) {
      // No Fix não há fila: o envio é testado na hora.
      this.mySubmission.set({ kind: 'validating' });
      await this.act(c => c.submit(this.matchId()!, this.code()), () => this.mySubmission.set({ kind: 'idle' }));
      return;
    }
    // O envio já fica como "na fila" até o evento confirmar a posição.
    this.mySubmission.set({ kind: 'queued', position: this.waiting().length + 1 });
    await this.act(c => c.submit(this.matchId()!, this.code()), () => this.mySubmission.set({ kind: 'idle' }));
  }

  // Testar: só os públicos (no Fix, os do projeto), fora da fila; não conta para a rodada.
  async test(): Promise<void> {
    if (!this.client || !this.matchId() || this.testing() || this.isStyle() || !this.isLive()) return;
    this.testing.set(true);
    this.lastOutput.set('test');
    this.lastOutputAt.set(clock());
    const code = this.code();
    try {
      this.lastTest.set(await this.client.test(this.matchId()!, code));
      this.testedCode.set(code);
    } catch (error) {
      this.lastTest.set(null);
      this.testedCode.set(null);
      this.notify('error', hubErrorMessage(error));
    } finally {
      this.testing.set(false);
    }
  }

  requestSkip(): Promise<void> {
    return this.act(c => c.requestSkip(this.matchId()!));
  }

  answerSkip(accept: boolean): Promise<void> {
    return this.act(c => c.answerSkip(this.matchId()!, accept));
  }

  forfeit(): Promise<void> {
    return this.act(c => c.forfeit(this.matchId()!));
  }

  async sendChat(text: string): Promise<boolean> {
    const trimmed = text.trim();
    if (!trimmed || trimmed.length > MAX_CHAT_LENGTH) return false;
    let ok = true;
    await this.act(c => c.sendChat(this.matchId()!, trimmed), () => (ok = false));
    return ok;
  }

  async report(reason: ReportReason, comment: string | null): Promise<boolean> {
    const matchId = this.matchId()!;
    try {
      if (this.finished() || this.connection() !== 'connected') {
        await firstValueFrom(this.api.report(matchId, reason, comment));
      } else {
        await this.client!.report(matchId, reason, comment);
      }
      this.notify('success', 'Denúncia enviada. A moderação vai analisar a partida.');
      this.reported.set(true);
      return true;
    } catch (error) {
      this.notify('error', hubErrorMessage(error));
      return false;
    }
  }

  dismissNotice(id: number): void {
    this.notices.update(list => list.filter(n => n.id !== id));
  }

  ngOnDestroy(): void {
    void this.teardown();
  }

  // ---------- Estado ----------

  applyState(state: MatchStateDto): void {
    this.measureOffset(state.serverTime);
    this.matchId.set(state.matchId);
    this.kind.set(state.kind);
    this.league.set(state.league);
    this.backgroundId.set(state.backgroundId);
    this.you.set(state.you);
    this.round.set(state.round);
    this.maxRounds.set(state.maxRounds);
    this.players.set(state.players);
    this.mode.set(state.mode ?? 'Fit');
    this.problem.set(state.problem);
    this.fix.set(state.fix ?? null);
    this.style.set(state.style ?? null);
    this.spectateHtml.set(state.spectateHtml ?? null);
    this.roundStartedAt.set(state.roundStartedAt ? Date.parse(state.roundStartedAt) : null);
    this.roundDeadline.set(state.roundDeadline ? Date.parse(state.roundDeadline) : null);
    this.skipRequest.set(state.skipRequest);
    this.chat.set(state.chat);
    this.finished.set(state.finished);

    const opponent = state.players.find(p => p.userId !== state.you);
    this.opponentGraceUntil.set(opponent && !opponent.connected && !opponent.isBot ? this.opponentGraceUntil() : null);

    this.waiting.set(
      state.players
        .filter(p => p.queuePosition !== null)
        .sort((a, b) => a.queuePosition! - b.queuePosition!)
        .map(p => p.userId)
    );
    const mine = state.players.find(p => p.userId === state.you);
    this.mySubmission.set(mine?.queuePosition ? { kind: 'queued', position: mine.queuePosition } : { kind: 'idle' });

    if (state.fix) {
      this.loadProject(state.fix, state.draft);
      this.lastSavedDraft = this.code();
      return;
    }

    const code = state.draft || state.problem?.starterCode || (state.style ? STYLE_STARTER : '');
    this.replaceCode(code);
    this.lastSavedDraft = code;
  }

  private loadProject(fix: FixRoundView, draft: string | null): void {
    const original = Object.fromEntries(fix.files.map(f => [f.path, f.content]));
    let files = original;
    if (draft) {
      try {
        const saved = JSON.parse(draft) as Record<string, string>;
        const sameFiles = Object.keys(saved).length === fix.files.length && fix.files.every(f => typeof saved[f.path] === 'string');
        if (sameFiles) files = saved;
      } catch {
        // Rascunho de outra rodada ou corrompido: começa dos arquivos originais.
      }
    }
    this.files.set(files);
    this.activeFile.set(fix.files.map(f => f.path).sort()[0] ?? null);
    this.replaceCode(JSON.stringify(files));
  }

  private registerHandlers(client: DuelClient): void {
    client.on<RoundStartedDto>(DuelEvent.RoundStarted, e => this.onRoundStarted(e));
    client.on<ValidationQueuedEvent>(DuelEvent.ValidationQueued, e => this.onValidationQueued(e));
    client.on<PlayerRefEvent>(DuelEvent.ValidationStarted, e => this.onValidationStarted(e));
    client.on<ValidationFinishedEvent>(DuelEvent.ValidationFinished, e => this.onValidationFinished(e));
    client.on<DuelValidationResultDto>(DuelEvent.ValidationResult, e => this.onValidationResult(e));
    client.on<ValidationDiscardedEvent>(DuelEvent.ValidationDiscarded, e => this.onValidationDiscarded(e));
    client.on<FixProgressEvent>(DuelEvent.FixProgress, e => this.onFixProgress(e));
    client.on<OpponentProgressEvent>(DuelEvent.OpponentProgress, e => this.onOpponentProgress(e));
    client.on<StyleSubmittedEvent>(DuelEvent.StyleSubmitted, e => this.onStyleSubmitted(e));
    client.on<SpectateSnapshotEvent>(DuelEvent.SpectateSnapshot, e => this.spectateHtml.set(e.html));
    client.on<RoundEvent>(DuelEvent.StyleEvaluating, () => this.onStyleEvaluating());
    client.on<StyleScoresEvent>(DuelEvent.StyleScores, e => this.onStyleScores(e));
    client.on<RoundWonEvent>(DuelEvent.RoundWon, e => this.onRoundWon(e));
    client.on<RoundEvent>(DuelEvent.RoundUnsolved, () => this.notify('warning', 'O tempo acabou e o desafio não foi resolvido.'));
    client.on<RoundEvent>(DuelEvent.BotFinished, () => this.notify('info', 'A Sombra de Treino terminou o desafio. Continue: seus pontos não mudam por isso.'));
    client.on<SkipRequestDto>(DuelEvent.SkipRequested, e => this.onSkipRequested(e));
    client.on<SkipAnsweredEvent>(DuelEvent.SkipAnswered, e => this.onSkipAnswered(e));
    client.on<SkipExpiredEvent>(DuelEvent.SkipExpired, e => this.onSkipExpired(e));
    client.on<OpponentDisconnectedEvent>(DuelEvent.OpponentDisconnected, e => this.onPlayerDisconnected(e));
    client.on<PlayerRefEvent>(DuelEvent.OpponentReconnected, e => this.onPlayerReconnected(e));
    client.on<ChatMessageDto>(DuelEvent.ChatMessage, e => this.chat.update(list => [...list, e].slice(-100)));
    client.on<MentorMessageEvent>(DuelEvent.MentorMessage, e => this.mentor.update(list => [...list, e]));
    client.on<MatchRewardDto>(DuelEvent.MatchEnded, e => this.onMatchEnded(e));

    client.onReconnecting(() => {
      if (!this.finished()) this.connection.set('reconnecting');
    });
    client.onReconnected(() => void this.join().catch(error => this.handleJoinFailure(error)));
    client.onClose(() => {
      if (!this.destroyed && !this.finished()) this.connection.set('lost');
    });
  }

  onRoundStarted(e: RoundStartedDto): void {
    this.measureOffset(e.serverTime);
    this.round.set(e.round);
    this.problem.set(e.problem);
    this.fix.set(e.fix ?? null);
    this.style.set(e.style ?? null);
    this.spectateHtml.set(null);
    this.styleEvaluating.set(false);
    this.roundStartedAt.set(Date.parse(e.startedAt));
    this.roundDeadline.set(Date.parse(e.deadline));
    this.skipRequest.set(null);
    this.waiting.set([]);
    this.validating.set(null);
    this.mySubmission.set({ kind: 'idle' });
    this.lastTest.set(null);
    this.testedCode.set(null);
    this.lastOutput.set(null);
    this.opponentProgress.set(null);
    this.applyScore(e.score);
    this.players.update(list => list.map(p => ({ ...p, fixSolved: 0, styleSubmitted: false })));
    if (e.fix) {
      this.loadProject(e.fix, null);
    } else if (e.style) {
      this.replaceCode(STYLE_STARTER);
    } else {
      this.replaceCode(e.problem?.starterCode ?? '');
    }

    if (e.reason === 'NewRound') {
      this.visualEvents.next({ type: 'clash', round: e.round });
    } else {
      this.visualEvents.next({ type: 'problemSwap', reason: e.reason });
      this.notify(
        'info',
        e.reason === 'TimeUp'
          ? `Ninguém venceu a tempo: ${this.challengeNoun(e)} nov${e.style ? 'a' : 'o'} da mesma dificuldade, com o cronômetro cheio.`
          : `Pulo aceito: ${this.challengeNoun(e)} nov${e.style ? 'a' : 'o'} da mesma dificuldade, com o cronômetro cheio.`
      );
    }
  }

  onValidationQueued(e: ValidationQueuedEvent): void {
    this.waiting.update(list => (list.includes(e.playerId) ? list : [...list, e.playerId]));
    if (e.playerId === this.you()) {
      this.mySubmission.set({ kind: 'queued', position: e.position });
    }
  }

  onValidationStarted(e: PlayerRefEvent): void {
    this.waiting.update(list => list.filter(id => id !== e.playerId));
    this.validating.set(e.playerId);
    if (e.playerId === this.you()) {
      this.mySubmission.set({ kind: 'validating' });
    } else {
      const position = this.waiting().indexOf(this.you() ?? '');
      if (position >= 0) this.mySubmission.set({ kind: 'queued', position: position + 1 });
    }
  }

  onValidationFinished(e: ValidationFinishedEvent): void {
    if (this.validating() === e.playerId) this.validating.set(null);
    if (e.playerId !== this.you() && !e.passed && !this.isFix()) {
      this.notify('info', 'O código do adversário falhou. A vez passa para a fila.');
    }
  }

  onValidationResult(e: DuelValidationResultDto): void {
    if (this.validating() === this.you()) this.validating.set(null);
    this.mySubmission.set({ kind: 'result', result: e });
  }

  onValidationDiscarded(e: ValidationDiscardedEvent): void {
    this.waiting.update(list => list.filter(id => id !== this.you()));
    this.mySubmission.set({ kind: 'discarded', message: e.message });
  }

  private challengeNoun(e: RoundStartedDto): string {
    return e.style ? 'tela' : e.fix ? 'projeto' : 'problema';
  }

  onStyleSubmitted(e: StyleSubmittedEvent): void {
    this.players.update(list => list.map(p => (p.userId === e.playerId ? { ...p, styleSubmitted: true } : p)));
    if (e.playerId === this.you()) {
      this.notify('success', 'Tela entregue! Agora você assiste o adversário até a avaliação.');
    } else {
      this.notify('info', `${this.opponent()?.displayName ?? 'O adversário'} entregou a tela.`);
    }
  }

  onStyleEvaluating(): void {
    this.styleEvaluating.set(true);
    this.notify('info', 'Avaliando as telas no navegador isolado…');
  }

  onStyleScores(e: StyleScoresEvent): void {
    this.styleEvaluating.set(false);
    this.styleScores.set(e);
    const mine = this.you() ? e.scores[this.you()!] : undefined;
    const theirs = this.opponent() ? e.scores[this.opponent()!.userId] : undefined;
    const parts = [mine !== undefined ? `você ${mine}` : null, theirs !== undefined ? `adversário ${theirs}` : null].filter(Boolean);
    this.notify('info', parts.length ? `Notas da rodada: ${parts.join(' · ')}.` : 'A avaliação falhou: a tela será trocada.');
  }

  onOpponentProgress(e: OpponentProgressEvent): void {
    if (e.playerId !== this.you()) {
      this.opponentProgress.set({ passed: e.passed, total: e.total });
    }
  }

  onFixProgress(e: FixProgressEvent): void {
    this.players.update(list => list.map(p => (p.userId === e.playerId ? { ...p, fixSolved: e.solved } : p)));
  }

  onRoundWon(e: RoundWonEvent): void {
    this.applyScore(e.score);
    this.waiting.set([]);
    this.validating.set(null);
    this.skipRequest.set(null);
    this.roundDeadline.set(null);
    this.visualEvents.next({ type: 'roundResult', round: e.round, youWon: e.winnerId === this.you() });
  }

  onSkipRequested(e: SkipRequestDto): void {
    this.skipRequest.set(e);
    if (e.requestedBy === this.you()) {
      this.notify('info', 'Pedido para pular enviado. Aguardando o adversário.');
    }
  }

  onSkipAnswered(e: SkipAnsweredEvent): void {
    this.skipRequest.set(null);
    if (e.accepted) {
      this.players.update(list => list.map(p => (p.userId === e.requestedBy ? { ...p, skipsLeft: Math.max(0, p.skipsLeft - 1) } : p)));
    } else if (e.requestedBy === this.you()) {
      this.notify('warning', 'O adversário recusou o pulo. O problema continua.');
    }
  }

  onSkipExpired(e: SkipExpiredEvent): void {
    this.skipRequest.set(null);
    if (e.requestedBy === this.you()) {
      this.notify('warning', 'O adversário não respondeu a tempo. O problema continua.');
    }
  }

  onPlayerDisconnected(e: OpponentDisconnectedEvent): void {
    this.setConnected(e.playerId, false);
    if (e.playerId !== this.you()) {
      this.opponentGraceUntil.set(Date.parse(e.graceUntil));
    }
  }

  onPlayerReconnected(e: PlayerRefEvent): void {
    this.setConnected(e.playerId, true);
    if (e.playerId !== this.you()) {
      this.opponentGraceUntil.set(null);
      this.notify('info', 'O adversário voltou.');
    }
  }

  onMatchEnded(e: MatchRewardDto): void {
    this.finished.set(true);
    this.reward.set(e);
    this.applyScore(e.score);
    this.roundDeadline.set(null);
    this.skipRequest.set(null);
    this.opponentGraceUntil.set(null);
    this.waiting.set([]);
    this.validating.set(null);
    this.wallet.setBalance(e.goldBalance);
    this.visualEvents.next({ type: 'matchEnd', reason: e.reason, result: e.result });
    // Liga, divisão e saldo novos (a colocação libera o ranqueado).
    this.auth.refreshPlayer().subscribe({ error: () => undefined });
  }

  // ---------- Internos ----------

  private async join(): Promise<void> {
    const state = await this.client!.joinMatch(this.matchId()!);
    this.applyState(state);
    this.connection.set('connected');
  }

  private async handleJoinFailure(error: unknown): Promise<void> {
    const message = hubErrorMessage(error);
    try {
      const summary = await firstValueFrom(this.api.match(this.matchId()!));
      if (summary.status !== 'InProgress') {
        this.summary.set(summary);
        this.finished.set(true);
        this.connection.set('connected');
        await this.client?.stop();
        return;
      }
    } catch {
      // Sem resumo: mostra o erro do hub.
    }
    this.fatalError.set(message);
    this.connection.set('lost');
  }

  private async act(action: (client: DuelClient) => Promise<void>, onError?: () => void): Promise<void> {
    if (!this.client || !this.matchId()) return;
    try {
      await action(this.client);
    } catch (error) {
      onError?.();
      this.notify('error', hubErrorMessage(error));
    }
  }

  private async flushDraft(): Promise<void> {
    const code = this.code();
    if (!this.client || this.connection() !== 'connected' || this.finished() || code === this.lastSavedDraft) {
      return;
    }
    this.lastSavedDraft = code;
    try {
      await this.client.saveDraft(this.matchId()!, code);
    } catch {
      this.lastSavedDraft = '';
    }
  }

  private replaceCode(code: string): void {
    this.code.set(code);
    this.codeVersion.update(v => v + 1);
  }

  private applyScore(score: Score): void {
    this.players.update(list => list.map(p => (p.userId in score ? { ...p, roundsWon: score[p.userId] } : p)));
  }

  private setConnected(userId: string, connected: boolean): void {
    this.players.update(list => list.map(p => (p.userId === userId ? { ...p, connected } : p)));
  }

  private measureOffset(serverTime: string): void {
    this.offsetMs = Date.parse(serverTime) - Date.now();
    this.nowMs.set(Date.now());
  }

  notify(tone: Notice['tone'], text: string): void {
    const id = ++this.noticeId;
    this.notices.update(list => [...list.slice(-3), { id, tone, text }]);
    setTimeout(() => this.dismissNotice(id), 6000);
  }

  private async teardown(): Promise<void> {
    this.destroyed = true;
    if (this.clockTimer) clearInterval(this.clockTimer);
    if (this.draftTimer) clearInterval(this.draftTimer);
    this.clockTimer = null;
    this.draftTimer = null;
    await this.flushDraft();
    const client = this.client;
    this.client = null;
    await client?.stop();
  }
}

function clock(): string {
  return new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit', second: '2-digit' });
}
