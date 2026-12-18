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
  overallRating: number | null;
  zone: LeagueZone;
  isYou: boolean;
}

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
