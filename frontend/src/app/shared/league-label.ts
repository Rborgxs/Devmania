import { League } from '../core/api/api.models';

const ROMAN = ['', 'I', 'II', 'III', 'IV'];

// "Safira III"; Cristal não tem divisão; sem liga, antes da colocação.
export function leagueLabel(league: League | null | undefined, division: number | null | undefined): string {
  if (!league) return 'Sem liga';
  if (league === 'Cristal' || !division) return league;
  return `${league} ${ROMAN[division] ?? division}`;
}

// 1.250 (milhar com ponto, como no Brasil).
export function thousands(value: number): string {
  return new Intl.NumberFormat('pt-BR').format(value);
}
