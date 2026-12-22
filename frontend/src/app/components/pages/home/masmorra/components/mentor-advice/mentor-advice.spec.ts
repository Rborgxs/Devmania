import { TestBed } from '@angular/core/testing';
import { MentorAdvice, topicTags } from './mentor-advice';
import { MentorToday, TopicStat } from '../../../../../../core/api/mentor.models';

function topic(label: string, successRate: number, attempts = 10): TopicStat {
  return { topic: 'Arrays', label, attempts, successes: 0, successRate, avgDurationMs: 0, lastPracticedAt: null, topError: 'None' };
}

describe('MentorAdvice', () => {
  it('picks the two strongest (≥ 70%) and the two weakest (< 50%) topics with attempts', () => {
    const tags = topicTags([
      topic('Arrays', 0.92), topic('Textos', 0.75), topic('Objetos', 0.8), topic('Matemática', 0.6),
      topic('Recursão', 0.48), topic('Pilhas', 0.3), topic('Nunca tentou', 0, 0)
    ]);
    expect(tags).toEqual([
      { label: 'Arrays', percent: 92, tone: 'good' },
      { label: 'Objetos', percent: 80, tone: 'good' },
      { label: 'Pilhas', percent: 30, tone: 'weak' },
      { label: 'Recursão', percent: 48, tone: 'weak' }
    ]);
  });

  it('shows the first advice of the day and the tags, without a chat button', () => {
    TestBed.configureTestingModule({ imports: [MentorAdvice] });
    const fixture = TestBed.createComponent(MentorAdvice);
    const today: MentorToday = {
      date: '2026-12-22', masterName: 'Aldric', masterImageUrl: null, freeTrainings: 0,
      advice: [{ kind: 'Train', topic: 'Recursion', text: 'Que tal a quest difícil de hoje?', link: null }],
      topics: [topic('Arrays', 0.92), topic('Recursão', 0.48)]
    };
    fixture.componentRef.setInput('today', today);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.mentor__title')!.textContent).toContain('Aldric');
    expect(el.querySelector('.mentor__text')!.textContent).toContain('Que tal a quest difícil de hoje?');
    expect(Array.from(el.querySelectorAll('.mentor__tag')).map(t => [t.textContent!.trim(), t.getAttribute('data-tone')])).toEqual([
      ['Arrays 92%', 'good'],
      ['Recursão 48%', 'weak']
    ]);
    expect(el.querySelector('button')).toBeNull();
  });
});
