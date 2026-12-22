import { TopicStat } from '../../../../core/api/mentor.models';
import { AcademyTopic } from '../../../../core/api/academy.models';
import { averageDuration, filterTopics, overallAccuracy, sessionTone, sortTopics, topicCards, trainingTotal, weakestTopic } from './academia.logic';

const TOPICS: AcademyTopic[] = [
  { topic: 'Arrays', label: 'Arrays', easy: 20, medium: 8, hard: 4 },
  { topic: 'Strings', label: 'Strings', easy: 10, medium: 10, hard: 8 },
  { topic: 'Objects', label: 'Objetos', easy: 10, medium: 6, hard: 4 },
  { topic: 'StacksQueues', label: 'Pilhas e filas', easy: 6, medium: 6, hard: 6 },
  { topic: 'Recursion', label: 'Recursão', easy: 8, medium: 8, hard: 8 },
  { topic: 'Math', label: 'Matemática', easy: 10, medium: 8, hard: 4 }
];

function stat(topic: TopicStat['topic'], successRate: number, attempts = 10, avgDurationMs = 0): TopicStat {
  return { topic, label: topic, attempts, successes: Math.round(attempts * successRate), successRate, avgDurationMs, lastPracticedAt: null, topError: 'None' };
}

const STATS = [stat('Arrays', 0.92), stat('Strings', 0.78), stat('Objects', 0.71), stat('Recursion', 0.48)];

describe('academia.logic', () => {
  const cards = topicCards(TOPICS, STATS);

  it('builds one card per topic with problem count, complexity and accuracy (null when never trained)', () => {
    const arrays = cards.find(c => c.topic === 'Arrays')!;
    expect([arrays.problems, arrays.complexity, arrays.accuracy, arrays.icon]).toEqual([32, 1, 92, '[ ]']);
    expect(cards.find(c => c.topic === 'Math')!.accuracy).toBeNull();
    expect(cards.find(c => c.topic === 'Recursion')!.complexity).toBe(3);
  });

  it('marks the weakest trained topic (ignores never trained)', () => {
    expect(weakestTopic(cards)).toBe('Recursion');
    expect(weakestTopic(topicCards(TOPICS, []))).toBeNull();
  });

  it('filters by search (accent-insensitive) and by chip', () => {
    expect(filterTopics(cards, 'recur', 'all', new Set()).map(c => c.topic)).toEqual(['Recursion']);
    expect(filterTopics(cards, 'matematica', 'all', new Set()).map(c => c.topic)).toEqual(['Math']);
    expect(filterTopics(cards, '', 'weak', new Set()).map(c => c.topic)).toEqual(['Recursion']);
    expect(filterTopics(cards, '', 'never', new Set()).map(c => c.topic).sort()).toEqual(['Math', 'StacksQueues']);
    expect(filterTopics(cards, '', 'recommended', new Set(['Strings'])).map(c => c.topic)).toEqual(['Strings']);
  });

  it('sorts by complexity up and down, by lowest accuracy and by name', () => {
    const up = sortTopics(cards, 'complexity-asc').map(c => c.complexity);
    expect(up).toEqual([...up].sort((a, b) => a - b));
    expect(sortTopics(cards, 'complexity-desc')[0].complexity).toBe(3);
    const byAcc = sortTopics(cards, 'accuracy').map(c => c.topic);
    expect(byAcc[0]).toBe('Recursion');
    expect(byAcc.slice(-2).sort()).toEqual(['Math', 'StacksQueues']);
    expect(sortTopics(cards, 'name')[0].label).toBe('Arrays');
  });

  it('computes the total, free when the credit is used', () => {
    expect(trainingTotal(20, 3, false)).toBe(60);
    expect(trainingTotal(20, 1, true)).toBe(0);
  });

  it('summarises performance: accuracy, weighted time and session tone', () => {
    expect(overallAccuracy([{ date: '2026-12-20', attempts: 4, successes: 3 }, { date: '2026-12-21', attempts: 0, successes: 0 }])).toBe(75);
    expect(overallAccuracy([])).toBeNull();
    expect(averageDuration([stat('Arrays', 1, 3, 240_000), stat('Strings', 1, 1, 276_000)])).toBe('4m09s');
    expect(averageDuration([])).toBeNull();
    expect([sessionTone({ solved: 3, questionCount: 3 }), sessionTone({ solved: 0, questionCount: 1 }), sessionTone({ solved: 4, questionCount: 5 })])
      .toEqual(['good', 'bad', 'mid']);
  });
});
