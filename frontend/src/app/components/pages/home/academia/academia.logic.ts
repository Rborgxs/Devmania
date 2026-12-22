import { AcademyTopic, DailyAttempts, TrainingSessionSummary } from '../../../../core/api/academy.models';
import { Difficulty } from '../../../../core/api/api.models';
import { Topic, TopicStat } from '../../../../core/api/mentor.models';

// Complexidade de cada assunto (fixa no front): 1 verde, 2 amarelas, 3 vermelhas.
export const COMPLEXITY: Record<Topic, 1 | 2 | 3> = {
  Arrays: 1,
  Strings: 1,
  Objects: 2,
  Math: 2,
  StacksQueues: 3,
  Recursion: 3
};

export const TOPIC_ICON: Record<Topic, string> = {
  Arrays: '[ ]',
  Strings: '"ab"',
  Objects: '{ }',
  Math: 'π',
  StacksQueues: '⇅',
  Recursion: 'f(n)'
};

export const TOPIC_SUMMARY: Record<Topic, string> = {
  Arrays: 'Percorrer, filtrar e transformar listas.',
  Strings: 'Manipular textos, palíndromos e contagens.',
  Objects: 'Chaves, valores e estruturas aninhadas.',
  Math: 'Primos, MDC, potências e sequências.',
  StacksQueues: 'Pilhas e filas para parênteses, histórico e ordem.',
  Recursion: 'Funções que chamam a si mesmas, casos base e pilha.'
};

export const DIFFICULTY_LABEL: Record<Difficulty, string> = { Easy: 'Fácil', Medium: 'Média', Hard: 'Difícil' };

export type TopicSort = 'complexity-asc' | 'complexity-desc' | 'accuracy' | 'name';
export type TopicFilter = 'all' | 'recommended' | 'weak' | 'never';

export const SORT_LABEL: Record<TopicSort, string> = {
  'complexity-asc': 'Complexidade ↑',
  'complexity-desc': 'Complexidade ↓',
  accuracy: 'Menor acerto',
  name: 'Nome'
};

export interface TopicCard {
  topic: Topic;
  label: string;
  icon: string;
  summary: string;
  problems: number;
  complexity: 1 | 2 | 3;
  attempts: number;
  // 0–100; nulo quando nunca treinou.
  accuracy: number | null;
}

export function topicCards(topics: AcademyTopic[], stats: TopicStat[]): TopicCard[] {
  return topics.map(t => {
    const stat = stats.find(s => s.topic === t.topic);
    const attempts = stat?.attempts ?? 0;
    return {
      topic: t.topic,
      label: t.label,
      icon: TOPIC_ICON[t.topic] ?? '?',
      summary: TOPIC_SUMMARY[t.topic] ?? '',
      problems: t.easy + t.medium + t.hard,
      complexity: COMPLEXITY[t.topic] ?? 2,
      attempts,
      accuracy: attempts > 0 ? Math.round((stat!.successRate ?? 0) * 100) : null
    };
  });
}

// Assunto com menor acerto, entre os que já têm pelo menos uma tentativa: ganha o selo "Dica do mestre".
export function weakestTopic(cards: TopicCard[]): Topic | null {
  const tried = cards.filter(c => c.accuracy !== null);
  if (tried.length === 0) return null;
  return tried.reduce((min, c) => (c.accuracy! < min.accuracy! ? c : min)).topic;
}

export function filterTopics(cards: TopicCard[], query: string, filter: TopicFilter, recommended: ReadonlySet<Topic>): TopicCard[] {
  const q = normalize(query.trim());
  return cards.filter(c => {
    if (q && !normalize(c.label).includes(q) && !normalize(c.summary).includes(q)) return false;
    switch (filter) {
      case 'recommended': return recommended.has(c.topic);
      case 'weak': return c.accuracy !== null && c.accuracy < 50;
      case 'never': return c.accuracy === null;
      default: return true;
    }
  });
}

export function sortTopics(cards: TopicCard[], sort: TopicSort): TopicCard[] {
  const byName = (a: TopicCard, b: TopicCard) => a.label.localeCompare(b.label, 'pt-BR');
  const list = [...cards];
  switch (sort) {
    case 'complexity-asc': return list.sort((a, b) => a.complexity - b.complexity || byName(a, b));
    case 'complexity-desc': return list.sort((a, b) => b.complexity - a.complexity || byName(a, b));
    // Menor acerto primeiro; quem nunca treinou vai para o fim.
    case 'accuracy': return list.sort((a, b) => (a.accuracy ?? 101) - (b.accuracy ?? 101) || byName(a, b));
    default: return list.sort(byName);
  }
}

export function trainingTotal(pricePerQuestion: number, count: number, free: boolean): number {
  return free ? 0 : pricePerQuestion * count;
}

// ---------- Desempenho ----------

export function accuracyTone(percent: number): 'good' | 'mid' | 'bad' {
  return percent >= 70 ? 'good' : percent >= 50 ? 'mid' : 'bad';
}

export function overallAccuracy(daily: DailyAttempts[]): number | null {
  const attempts = daily.reduce((sum, d) => sum + d.attempts, 0);
  if (attempts === 0) return null;
  return Math.round((daily.reduce((sum, d) => sum + d.successes, 0) / attempts) * 100);
}

// Média do tempo por questão, pesada pelas tentativas de cada assunto. Nulo sem dado.
export function averageDuration(stats: TopicStat[]): string | null {
  const withTime = stats.filter(s => s.attempts > 0 && s.avgDurationMs > 0);
  const attempts = withTime.reduce((sum, s) => sum + s.attempts, 0);
  if (attempts === 0) return null;
  const ms = withTime.reduce((sum, s) => sum + s.avgDurationMs * s.attempts, 0) / attempts;
  const total = Math.round(ms / 1000);
  const minutes = Math.floor(total / 60);
  const seconds = total % 60;
  return minutes > 0 ? `${minutes}m${String(seconds).padStart(2, '0')}s` : `${seconds}s`;
}

export function sessionTone(session: Pick<TrainingSessionSummary, 'solved' | 'questionCount'>): 'good' | 'mid' | 'bad' {
  if (session.solved >= session.questionCount) return 'good';
  return session.solved === 0 ? 'bad' : 'mid';
}

export function dayLabel(iso: string, now = new Date()): string {
  const d = new Date(iso);
  const start = (x: Date) => new Date(x.getFullYear(), x.getMonth(), x.getDate()).getTime();
  const days = Math.round((start(now) - start(d)) / 86_400_000);
  if (days === 0) return 'hoje';
  if (days === 1) return 'ontem';
  return `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}`;
}

function normalize(text: string): string {
  return text.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
}
