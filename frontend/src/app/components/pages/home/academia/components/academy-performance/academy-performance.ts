import { Component, computed, input } from '@angular/core';
import { AcademyOverview, PlayerStats } from '../../../../../../core/api/academy.models';
import { DIFFICULTY_LABEL, accuracyTone, averageDuration, dayLabel, overallAccuracy, sessionTone } from '../../academia.logic';

// "Seu desempenho" nos últimos 30 dias: números, barras por dia, acerto por assunto e últimos treinos.
@Component({
  selector: 'app-academy-performance',
  standalone: true,
  templateUrl: './academy-performance.html',
  styleUrl: './academy-performance.css'
})
export class AcademyPerformance {
  readonly stats = input<PlayerStats | null>(null);
  readonly overview = input<AcademyOverview | null>(null);

  readonly accuracy = computed(() => overallAccuracy(this.stats()?.daily ?? []));
  readonly trainings = computed(() => this.overview()?.sessions.length ?? 0);
  readonly avgTime = computed(() => averageDuration(this.stats()?.topics ?? []));

  readonly days = computed(() =>
    (this.stats()?.daily ?? []).map(d => {
      const percent = d.attempts > 0 ? Math.round((d.successes / d.attempts) * 100) : 0;
      return {
        date: d.date,
        label: `${d.date.slice(8, 10)}/${d.date.slice(5, 7)}: ${d.successes} de ${d.attempts}`,
        height: d.attempts > 0 ? Math.max(8, percent) : 0,
        tone: accuracyTone(percent)
      };
    }));

  readonly topics = computed(() =>
    (this.stats()?.topics ?? [])
      .filter(t => t.attempts > 0)
      .map(t => ({ label: t.label, percent: Math.round(t.successRate * 100) }))
      .sort((a, b) => b.percent - a.percent)
      .map(t => ({ ...t, tone: accuracyTone(t.percent) })));

  readonly recent = computed(() =>
    (this.overview()?.sessions ?? []).slice(0, 3).map(s => ({
      id: s.id,
      day: dayLabel(s.startedAt),
      what: `${this.topicLabel(s.topic)} · ${DIFFICULTY_LABEL[s.difficulty].toLowerCase()} · ${s.questionCount} ${s.questionCount === 1 ? 'questão' : 'questões'}`,
      score: `${s.solved}/${s.questionCount}`,
      tone: sessionTone(s)
    })));

  private topicLabel(topic: string): string {
    return this.overview()?.topics.find(t => t.topic === topic)?.label ?? topic;
  }
}
