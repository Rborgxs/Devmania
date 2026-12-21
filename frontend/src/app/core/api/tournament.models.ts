import { GameMode } from './duel.models';

export type TournamentStatus = 'Open' | 'Running' | 'Finished' | 'Cancelled';
export type TournamentMatchResult = 'Pending' | 'Played' | 'WalkOver' | 'Bye' | 'NoShow';

export interface Season {
  key: string;
  theme: string;
  description: string;
  mode: GameMode;
}

export interface TournamentRound {
  round: number;
  name: string;
  startsAt: string;
  readyDeadline: string;
  endsAt: string;
}

export interface TournamentPlayer {
  userId: string;
  displayName: string;
  seed: number | null;
  rating: number | null;
}

export interface TournamentMatch {
  id: string;
  round: number;
  slot: number;
  playerA: TournamentPlayer | null;
  playerB: TournamentPlayer | null;
  readyA: boolean;
  readyB: boolean;
  matchId: string | null;
  winnerId: string | null;
  result: TournamentMatchResult;
  rematch: boolean;
  readyDeadline: string;
}

export interface TournamentPrize {
  userId: string;
  displayName: string;
  place: number;
  amount: number;
}

export interface Tournament {
  id: string;
  fridayDate: string;
  mode: GameMode;
  seasonKey: string;
  status: TournamentStatus;
  registrationClosesAt: string;
  entries: number;
  capacity: number;
  rounds: TournamentRound[];
  players: TournamentPlayer[];
  matches: TournamentMatch[];
  prizes: TournamentPrize[];
  isRegistered: boolean;
  canRegister: boolean;
  blockedReason: string | null;
  myMatchId: string | null;
}

export interface TournamentBoard {
  season: Season;
  live: Tournament | null;
  upcoming: Tournament | null;
  firstPrize: number;
  secondPrize: number;
  semifinalPrize: number;
}

export interface TournamentReady {
  tournamentMatchId: string;
  bothReady: boolean;
  matchId: string | null;
}

export const TOURNAMENT_STATUS_LABEL: Record<TournamentStatus, string> = {
  Open: 'Inscrições abertas',
  Running: 'Em andamento',
  Finished: 'Encerrado',
  Cancelled: 'Cancelado'
};
