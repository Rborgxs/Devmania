// Tipos que espelham os DTOs de duelo da API (backend/src/DevMania.Application/Dtos/DuelDtos.cs).
// Valem para o REST e para os hubs do SignalR: os dois usam camelCase e enums como texto.

import { Difficulty, ExampleDto, League, TestResult } from './api.models';

export type GameMode = 'Fit' | 'Fix' | 'Style';
export type MatchKind = 'Ranked' | 'Placement' | 'Tournament';
export type MatchStatus = 'InProgress' | 'Finished' | 'Annulled';
export type MatchEndReason = 'RoundsWon' | 'Forfeit' | 'Disconnected' | 'Annulled' | 'PlacementCompleted';
export type ReportReason = 'Offensive' | 'Cheating' | 'Abandonment' | 'Other';
export type DuelResultKind = 'Victory' | 'Defeat' | 'Annulled' | 'PlacementCompleted';

/** Por que a rodada (re)começou: rodada nova, tempo esgotado ou pulo aceito. */
export type ProblemChangeReason = 'NewRound' | 'TimeUp' | 'Skipped';

/** Placar por jogador: a chave é o UserId. */
export type Score = Record<string, number>;

// ---------- Matchmaking ----------

/** Evento QueueStatus (a cada 5 s): espera, faixa atual de rating (±window) e jogadores na fila. */
export interface QueueStatusDto {
  mode: GameMode;
  rating: number;
  waitedSeconds: number;
  window: number;
  playersInQueue: number;
}

/** Evento MatchFound e resposta de POST /placement/start. */
export interface MatchFoundDto {
  matchId: string;
  kind: MatchKind;
}

// ---------- Estado do duelo ----------

export interface DuelPlayerDto {
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  isBot: boolean;
  connected: boolean;
  roundsWon: number;
  skipsLeft: number;
  queuePosition: number | null;
  /** Fix: bugs corrigidos no último envio validado da rodada. */
  fixSolved: number;
  /** Style: já entregou a tela nesta rodada. */
  styleSubmitted: boolean;
}

/** Problema da rodada. Só os exemplos aparecem; os testes nunca saem do servidor. */
export interface DuelProblemView {
  id: number;
  title: string;
  description: string;
  functionName: string;
  starterCode: string;
  examples: ExampleDto[];
  difficulty: Difficulty;
  testCount: number;
}

/** Arquivo do projeto do Fix, já sem as linhas removidas. */
export interface FixFileDto {
  path: string;
  content: string;
}

/** Projeto da rodada do Fix: os testes ficam no servidor; o jogador vê o resultado de cada envio. */
export interface FixRoundView {
  variantId: number;
  title: string;
  description: string;
  difficulty: Difficulty;
  files: FixFileDto[];
  totalBugs: number;
  testCount: number;
}

/** Evento FixProgress: bugs corrigidos por um jogador (a barra de progresso dos dois). */
export interface FixProgressEvent {
  playerId: string;
  solved: number;
  total: number;
}

/** Tela da rodada do Style: a referência (PNG, com JWT) e o tamanho em que o envio é comparado. */
export interface StyleRoundView {
  templateId: number;
  title: string;
  description: string;
  difficulty: Difficulty;
  width: number;
  height: number;
  imageUrl: string;
}

export interface StyleSubmittedEvent {
  playerId: string;
  at: string;
}

/** HTML atual do adversário, só para quem já entregou. */
export interface SpectateSnapshotEvent {
  playerId: string;
  html: string;
}

/** Notas da rodada (0 a 100), por jogador que entregou. */
export interface StyleScoresEvent {
  round: number;
  scores: Score;
}

export interface SkipRequestDto {
  requestedBy: string;
  expiresAt: string;
}

export interface ChatMessageDto {
  fromUserId: string;
  displayName: string;
  text: string;
  at: string;
}

/** Resposta de JoinMatch: estado completo, também usado ao reconectar. */
export interface MatchStateDto {
  matchId: string;
  kind: MatchKind;
  league: League;
  backgroundId: string;
  you: string;
  round: number;
  maxRounds: number;
  players: DuelPlayerDto[];
  problem: DuelProblemView | null;
  roundStartedAt: string | null;
  roundDeadline: string | null;
  serverTime: string;
  skipRequest: SkipRequestDto | null;
  draft: string;
  chat: ChatMessageDto[];
  finished: boolean;
  mode: GameMode;
  /** Fix: o projeto da rodada (no Fit vem `problem`). */
  fix: FixRoundView | null;
  /** Style: a tela da rodada. */
  style: StyleRoundView | null;
  /** Style: o HTML do adversário, se você já entregou. */
  spectateHtml: string | null;
}

export interface RoundStartedDto {
  round: number;
  /** No Fit vem `problem`; no Fix vem `fix`. */
  problem: DuelProblemView | null;
  fix?: FixRoundView | null;
  style?: StyleRoundView | null;
  startedAt: string;
  deadline: string;
  serverTime: string;
  reason: ProblemChangeReason;
  score: Score;
}

/** Evento ValidationResult, só para quem enviou. Os testes ocultos vêm mascarados. */
export interface DuelValidationResultDto {
  passed: boolean;
  compileError: boolean;
  message: string | null;
  passedTests: number;
  totalTests: number;
  tests: TestResult[];
}

export interface PlacementResultDto {
  points: number;
  league: League;
  division: number;
  solved: Difficulty[];
}

/** Evento MatchEnded: pop-up de recompensas, por jogador. */
export interface MatchRewardDto {
  matchId: string;
  result: DuelResultKind;
  reason: MatchEndReason;
  score: Score;
  gold: number;
  goldBalance: number;
  ratingVisible: boolean;
  ratingBefore: number | null;
  ratingAfter: number | null;
  ratingDelta: number | null;
  placement: PlacementResultDto | null;
  /** Bits que a partida somou na semana (seção 5.4). */
  bits: number;
  /** Falso depois das 20 partidas da semana, na desistência da 1ª rodada, na anulada e na colocação. */
  bitsCounted: boolean;
}

// ---------- Eventos com payload anônimo no servidor ----------

export interface PlayerRefEvent {
  playerId: string;
}

export interface ValidationQueuedEvent {
  playerId: string;
  position: number;
}

export interface ValidationFinishedEvent {
  playerId: string;
  passed: boolean;
}

export interface ValidationDiscardedEvent {
  message: string;
}

export interface RoundWonEvent {
  round: number;
  winnerId: string;
  score: Score;
}

export interface RoundEvent {
  round: number;
}

export interface SkipAnsweredEvent {
  requestedBy: string;
  accepted: boolean;
}

export interface SkipExpiredEvent {
  requestedBy: string;
}

export interface OpponentDisconnectedEvent {
  playerId: string;
  graceUntil: string;
}

export interface MentorMessageEvent {
  text: string;
  at: string;
}

// ---------- REST ----------

export interface MatchPlayerSummaryDto {
  userId: string;
  displayName: string;
  roundsWon: number;
  forfeited: boolean;
  ratingDelta: number | null;
  goldEarned: number;
}

export interface MatchSummaryDto {
  id: string;
  mode: GameMode;
  kind: MatchKind;
  status: MatchStatus;
  league: League;
  startedAt: string;
  endedAt: string | null;
  winnerId: string | null;
  endReason: MatchEndReason | null;
  players: MatchPlayerSummaryDto[];
}

export interface PlacementStatusDto {
  done: boolean;
  league: League | null;
  division: number | null;
  activeMatchId: string | null;
}

/** Nomes dos eventos do DuelHub (DuelEvents no DuelCoordinator.cs). */
export const DuelEvent = {
  RoundStarted: 'RoundStarted',
  ValidationQueued: 'ValidationQueued',
  ValidationStarted: 'ValidationStarted',
  ValidationResult: 'ValidationResult',
  ValidationFinished: 'ValidationFinished',
  ValidationDiscarded: 'ValidationDiscarded',
  FixProgress: 'FixProgress',
  StyleSubmitted: 'StyleSubmitted',
  StyleEvaluating: 'StyleEvaluating',
  StyleScores: 'StyleScores',
  SpectateSnapshot: 'SpectateSnapshot',
  RoundWon: 'RoundWon',
  RoundUnsolved: 'RoundUnsolved',
  BotFinished: 'BotFinished',
  SkipRequested: 'SkipRequested',
  SkipAnswered: 'SkipAnswered',
  SkipExpired: 'SkipExpired',
  OpponentDisconnected: 'OpponentDisconnected',
  OpponentReconnected: 'OpponentReconnected',
  ChatMessage: 'ChatMessage',
  MentorMessage: 'MentorMessage',
  MatchEnded: 'MatchEnded'
} as const;

export type DuelEventName = (typeof DuelEvent)[keyof typeof DuelEvent];

/** Nomes dos eventos do MatchmakingHub (MatchmakingService.cs). */
export const MatchmakingEvent = {
  QueueStatus: 'QueueStatus',
  MatchFound: 'MatchFound'
} as const;

/** Rótulos dos motivos de denúncia, na ordem do enum ReportReason. */
export const REPORT_REASONS: { value: ReportReason; label: string }[] = [
  { value: 'Offensive', label: 'Linguagem ofensiva' },
  { value: 'Cheating', label: 'Trapaça' },
  { value: 'Abandonment', label: 'Abandono' },
  { value: 'Other', label: 'Outro motivo' }
];
