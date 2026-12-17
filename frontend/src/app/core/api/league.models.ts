// Tipos das ligas semanais (backend/src/DevMania.Application/Dtos/LeagueDtos.cs).
import { League } from './api.models';

export type LeagueZone = 'Promotion' | 'Stay' | 'Relegation';
export type RankingMetric = 'Bits' | 'OverallRating';

export interface LeagueStandingDto {
  position: number;
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  bits: number;
  matchesCounted: number;
  /** Nulo nas ligas da base, onde o rating é oculto. */
  overallRating: number | null;
  zone: LeagueZone;
  isYou: boolean;
}

/** GET /leagues/me/group: a semana, o progresso e o ranking do grupo (a partir da 5ª partida). */
export interface MyLeagueDto {
  league: League | null;
  division: number | null;
  metric: RankingMetric;
  weekStartsAt: string;
  weekEndsAt: string;
  bits: number;
  matchesPlayed: number;
  matchesCounted: number;
  matchesCountedLimit: number;
  minimumMatches: number;
  inGroup: boolean;
  waitingForWeekClose: boolean;
  position: number | null;
  zone: LeagueZone | null;
  groupSize: number;
  promotionCount: number;
  relegationCount: number;
  standings: LeagueStandingDto[];
}

export interface GlobalStandingDto {
  /** Nula para quem ainda não fez as 5 partidas da semana. */
  position: number | null;
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  overallRating: number;
  matchesThisWeek: number;
  ranked: boolean;
  isYou: boolean;
}

export interface GlobalRankingDto {
  capacity: number;
  minimumMatches: number;
  weekEndsAt: string;
  players: GlobalStandingDto[];
}
