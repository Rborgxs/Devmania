import { DuelPlayerDto, MatchStateDto } from '../core/api/duel.models';

export const ME = 'me-1';
export const OPPONENT = 'op-2';

export function player(overrides: Partial<DuelPlayerDto> = {}): DuelPlayerDto {
  return {
    userId: ME, displayName: 'ByteCavaleiro', avatarUrl: null, isBot: false, connected: true, roundsWon: 0, skipsLeft: 2,
    queuePosition: null, fixSolved: 0, styleSubmitted: false, skin: 'cavaleiro-1', league: 'Safira', division: 2, rating: 812,
    ...overrides
  };
}

// Estado de uma partida Fit em andamento, com o relógio do servidor em "agora".
export function duelState(overrides: Partial<MatchStateDto> = {}): MatchStateDto {
  const now = Date.now();
  return {
    matchId: 'match-1', kind: 'Ranked', league: 'Safira', backgroundId: 'safira', you: ME, round: 2, maxRounds: 3,
    players: [player(), player({ userId: OPPONENT, displayName: 'OrcDoBackend', skin: 'orc-1', rating: 834 })],
    problem: {
      id: 1, title: 'A torre mais alta', description: 'Retorne o índice da torre mais alta.', functionName: 'torreMaisAlta',
      starterCode: 'function torreMaisAlta(a) {}', examples: [{ input: '[3, 9, 2, 9]', output: '1', explanation: null }],
      difficulty: 'Easy', testCount: 5
    },
    roundStartedAt: new Date(now - 60_000).toISOString(),
    roundDeadline: new Date(now + 7 * 60_000).toISOString(),
    serverTime: new Date(now).toISOString(),
    skipRequest: null, draft: '', chat: [], finished: false, mode: 'Fit', fix: null, style: null, spectateHtml: null,
    ...overrides
  };
}
