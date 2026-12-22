import { Component, computed, input } from '@angular/core';
import { MentorToday, TopicStat } from '../../../../../../core/api/mentor.models';
import { masterProfileSrc } from '../../../duel/duel-format';

export const GOOD_RATE = 0.7;
export const WEAK_RATE = 0.5;

export interface TopicTag {
  label: string;
  percent: number;
  tone: 'good' | 'weak';
}

// Os 2 assuntos mais fortes (≥ 70%) e os 2 mais fracos (< 50%), entre os que já têm tentativas.
export function topicTags(topics: TopicStat[]): TopicTag[] {
  const tried = topics.filter(t => t.attempts > 0);
  const tag = (t: TopicStat, tone: TopicTag['tone']): TopicTag => ({ label: t.label, percent: Math.round(t.successRate * 100), tone });
  const good = [...tried].filter(t => t.successRate >= GOOD_RATE).sort((a, b) => b.successRate - a.successRate).slice(0, 2);
  const weak = [...tried].filter(t => t.successRate < WEAK_RATE).sort((a, b) => a.successRate - b.successRate).slice(0, 2);
  return [...good.map(t => tag(t, 'good')), ...weak.map(t => tag(t, 'weak'))];
}

@Component({
  selector: 'app-mentor-advice',
  standalone: true,
  template: `
    <section class="mentor" aria-labelledby="mentor-title">
      <img class="mentor__portrait" [src]="portrait()" [alt]="name()">
      <h2 id="mentor-title" class="mentor__title">Conselho do mestre {{ name() }}</h2>
      <p class="mentor__text">“{{ advice() }}”</p>
      @if (tags().length > 0) {
        <ul class="mentor__tags">
          @for (tag of tags(); track tag.label) {
            <li class="mentor__tag" [attr.data-tone]="tag.tone">{{ tag.label }} {{ tag.percent }}%</li>
          }
        </ul>
      }
    </section>
  `,
  styleUrl: './mentor-advice.css'
})
export class MentorAdvice {
  readonly today = input.required<MentorToday | null>();
  readonly fallbackName = input('');
  readonly fallbackImage = input<string | null>(null);

  readonly name = computed(() => this.today()?.masterName ?? this.fallbackName());
  readonly portrait = computed(() => masterProfileSrc(this.today()?.masterImageUrl ?? this.fallbackImage()));
  readonly advice = computed(
    () => this.today()?.advice[0]?.text ?? 'Comece pelas quests de hoje: cada uma me conta um pouco de como você pensa.'
  );
  readonly tags = computed(() => topicTags(this.today()?.topics ?? []));
}
