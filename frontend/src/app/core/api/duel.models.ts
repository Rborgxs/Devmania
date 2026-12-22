// DTOs de duelo, iguais no REST e nos hubs do SignalR.

import { Difficulty, ExampleDto, League, TestResult } from './api.models';

export type GameMode = 'Fit' | 'Fix' | 'Style';
export type MatchKind = 'Ranked' | 'Placement' | 'Tournament' | 'Friendly';
export type MatchStatus = 'InProgress' | 'Finished' | 'Annulled';
export type MatchEndReason = 'RoundsWon' | 'Forfeit' | 'Disconnected' | 'Annulled' | 'PlacementCompleted';
export type ReportReason = 'Offensive' | 'Cheating' | 'Abandonment' | 'Other';
export type DuelResultKind = 'Victory' | 'Defeat' | 'Annulled' | 'PlacementCompleted';

export type ProblemChangeReason = 'NewRound' | 'TimeUp' | 'Skipped';

export type Score = Record<string, number>;

// ---------- Matchmaking ----------

export interface QueueStatusDto {
  mode: GameMode;
  rating: number;
  waitedSeconds: number;
  window: number;
  playersInQueue: number;
}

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
  fixSolved: number;
  styleSubmitted: boolean;
  // Placar e cenas: skin equipada, liga e o rating (só a partir de Safira).
  skin?: string | null;
  league?: League | null;
  division?: number | null;
  rating?: number | null;
}

// Progresso do oponente: só a contagem dos testes públicos.
export interface OpponentProgressEvent {
  playerId: string;
  passed: number;
  total: number;
}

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

export interface FixFileDto {
  path: string;
  content: string;
}

export interface FixRoundView {
  variantId: number;
  title: string;
  description: string;
  difficulty: Difficulty;
  files: FixFileDto[];
  totalBugs: number;
  testCount: number;
}

export interface FixProgressEvent {
  playerId: string;
  solved: number;
  total: number;
}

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

export interface SpectateSnapshotEvent {
  playerId: string;
  html: string;
}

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
  fix: FixRoundView | null;
  style: StyleRoundView | null;
  spectateHtml: string | null;
}

export interface RoundStartedDto {
  round: number;
  problem: DuelProblemView | null;
  fix?: FixRoundView | null;
  style?: StyleRoundView | null;
  startedAt: string;
  deadline: string;
  serverTime: string;
  reason: ProblemChangeReason;
  score: Score;
}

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
  bits: number;
  bitsCounted: boolean;
  opponentId?: string | null;
  opponentRatingDelta?: number | null;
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

export const DuelEvent = {
  RoundStarted: 'RoundStarted',
  ValidationQueued: 'ValidationQueued',
  ValidationStarted: 'ValidationStarted',
  ValidationResult: 'ValidationResult',
  ValidationFinished: 'ValidationFinished',
  ValidationDiscarded: 'ValidationDiscarded',
  FixProgress: 'FixProgress',
  OpponentProgress: 'OpponentProgress',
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

export const MatchmakingEvent = {
  QueueStatus: 'QueueStatus',
  MatchFound: 'MatchFound'
} as const;

export const REPORT_REASONS: { value: ReportReason; label: string }[] = [
  { value: 'Offensive', label: 'Linguagem ofensiva' },
  { value: 'Cheating', label: 'Trapaça' },
  { value: 'Abandonment', label: 'Abandono' },
  { value: 'Other', label: 'Outro motivo' }
];
