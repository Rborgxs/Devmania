import { Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { PracticeApi } from '../core/api/practice-api';
import {
  HintDto,
  ProgrammingLanguage,
  QuestDetail,
  RunResponse,
  StarterDto,
  SubmitResponse,
  TestResult
} from '../core/api/api.models';
import { toApiError } from '../core/api/api-error';
import { WalletService } from './wallet';
import { AuthService } from './auth';

export interface MentorChatMessage {
  id: string;
  sender: 'user' | 'mentor';
  text: string;
  timestamp: string;
}

export type InfoTab = 'objetivo' | 'testes' | 'resultados' | 'mentor';
export type SubmitPhase = 'idle' | 'processing' | 'victory' | 'reward';

/** Teste público com o último resultado de Rodar/Debug, para a aba de testes. */
export interface PublicTestView {
  order: number;
  call: string;
  expected: string;
  result: TestResult | null;
}

export const LANGUAGE_LABELS: Record<ProgrammingLanguage, string> = {
  JavaScript: 'JavaScript',
  Python: 'Python',
  CSharp: 'C#'
};

/**
 * Estado da tela da Prática (quest diária ou desafio semanal). Tudo que vale ponto vem do
 * servidor: o tempo de início, o resultado dos testes, o ouro e as dicas. Aqui ficam só os
 * signals que a tela mostra e o rascunho do código, guardado por linguagem.
 */
@Injectable({ providedIn: 'root' })
export class BattleStateService {
  private readonly api = inject(PracticeApi);
  private readonly wallet = inject(WalletService);
  private readonly auth = inject(AuthService);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly quest = signal<QuestDetail | null>(null);
  readonly loading = signal(false);
  readonly loadError = signal<string | null>(null);
  readonly actionError = signal<string | null>(null);

  readonly activeTab = signal<InfoTab>('objetivo');
  readonly isWeeklyChallenge = computed(() => this.quest()?.kind === 'Weekly');

  // ---------- Linguagem e código ----------
  readonly language = signal<ProgrammingLanguage>('JavaScript');
  readonly languages = computed<ProgrammingLanguage[]>(() => this.quest()?.starters.map(s => s.language) ?? []);
  readonly starter = computed<StarterDto | null>(() =>
    this.quest()?.starters.find(s => s.language === this.language()) ?? null
  );
  private readonly drafts = signal<Partial<Record<ProgrammingLanguage, string>>>({});
  readonly currentCode = computed(() => this.drafts()[this.language()] ?? this.starter()?.starterCode ?? '');

  // ---------- Cronômetro (o início vem do servidor) ----------
  readonly startedAt = signal<number | null>(null);
  readonly now = signal(Date.now());
  readonly elapsedSeconds = computed(() => {
    const start = this.startedAt();
    return start === null ? 0 : Math.max(0, Math.floor((this.now() - start) / 1000));
  });
  private clock?: ReturnType<typeof setInterval>;

  // ---------- Rodar / Debug ----------
  readonly running = signal(false);
  readonly showLogs = signal(false);
  readonly lastRun = signal<RunResponse | null>(null);

  readonly publicTests = computed<PublicTestView[]>(() => {
    const quest = this.quest();
    if (!quest) return [];
    const fn = this.starter()?.functionName ?? 'f';
    const results = this.lastRun()?.tests ?? [];
    return quest.publicTests.map(test => ({
      order: test.order,
      call: formatCall(fn, test.inputJson),
      expected: test.expectedJson,
      result: results.find(r => r.order === test.order) ?? null
    }));
  });

  readonly allPublicTestsPassed = computed(() => {
    const run = this.lastRun();
    return run !== null && !run.compileError && run.totalTests > 0 && run.passedTests === run.totalTests;
  });

  // ---------- Verificar (entrega) ----------
  readonly submitPhase = signal<SubmitPhase>('idle');
  readonly lastSubmit = signal<SubmitResponse | null>(null);
  readonly lastRewardSummary = computed(() => this.lastSubmit()?.reward ?? null);

  // ---------- Dicas e chat do mestre ----------
  readonly hints = signal<HintDto[]>([]);
  readonly buyingHint = signal<number | null>(null);
  readonly hintsClosed = computed(() => this.quest()?.completed === true || !this.quest()?.playable);

  readonly mentorMessages = signal<MentorChatMessage[]>([greeting()]);

  /** Abre a quest: carrega o detalhe, escolhe a linguagem preferida e inicia o cronômetro no servidor. */
  load(questId: number): void {
    this.reset();
    this.loading.set(true);

    this.api.quest(questId).subscribe({
      next: quest => {
        this.quest.set(quest);
        this.hints.set(quest.hints);
        const preferred = this.auth.player()?.preferredLanguage;
        const available = quest.starters.map(s => s.language);
        this.language.set(preferred && available.includes(preferred) ? preferred : available[0] ?? 'JavaScript');
        this.loading.set(false);

        if (quest.startedAt) {
          this.startClock(quest.startedAt);
        }
        if (quest.playable && !quest.completed) {
          this.api.start(questId).subscribe({
            next: started => this.startClock(started.startedAt),
            error: () => undefined
          });
        }
      },
      error: err => {
        this.loadError.set(toApiError(err).message);
        this.loading.set(false);
      }
    });
  }

  setActiveTab(tab: InfoTab): void {
    this.activeTab.set(tab);
  }

  setLanguage(language: ProgrammingLanguage): void {
    this.language.set(language);
    this.lastRun.set(null);
  }

  updateCode(code: string): void {
    this.drafts.update(drafts => ({ ...drafts, [this.language()]: code }));
  }

  resetCode(): void {
    this.drafts.update(drafts => {
      const copy = { ...drafts };
      delete copy[this.language()];
      return copy;
    });
  }

  setRunResult(result: RunResponse): void {
    this.lastRun.set(result);
  }

  setSubmitPhase(phase: SubmitPhase): void {
    this.submitPhase.set(phase);
  }

  setSubmitResult(result: SubmitResponse): void {
    this.lastSubmit.set(result);
    if (result.reward) {
      this.wallet.setBalance(result.reward.goldBalance);
    }
    if (result.passed) {
      this.quest.update(q => (q ? { ...q, completed: true } : q));
      this.stopClock();
    }
  }

  /** Compra a dica de número {@link order}, pagando em ouro no servidor. */
  unlockHint(order: number): void {
    const quest = this.quest();
    if (!quest || this.buyingHint() !== null) return;

    this.buyingHint.set(order);
    this.actionError.set(null);
    this.api.unlockHint(quest.id, order).subscribe({
      next: response => {
        this.hints.update(hints => hints.map(h => (h.order === order ? { ...h, unlocked: true, text: response.text } : h)));
        this.wallet.setBalance(response.goldBalance);
        this.addChatMessage({
          id: crypto.randomUUID(),
          sender: 'mentor',
          text: `Dica ${order}: ${response.text}`,
          timestamp: clockLabel()
        });
        this.buyingHint.set(null);
      },
      error: err => {
        this.actionError.set(toApiError(err).message);
        this.buyingHint.set(null);
      }
    });
  }

  addChatMessage(message: MentorChatMessage): void {
    this.mentorMessages.update(msgs => [...msgs, message]);
  }

  stopClock(): void {
    clearInterval(this.clock);
    this.clock = undefined;
  }

  private startClock(startedAt: string): void {
    this.startedAt.set(new Date(startedAt).getTime());
    this.now.set(Date.now());
    if (!this.isBrowser || this.clock) return;
    this.clock = setInterval(() => this.now.set(Date.now()), 1000);
  }

  private reset(): void {
    this.stopClock();
    this.quest.set(null);
    this.loadError.set(null);
    this.actionError.set(null);
    this.activeTab.set('objetivo');
    this.drafts.set({});
    this.startedAt.set(null);
    this.lastRun.set(null);
    this.lastSubmit.set(null);
    this.submitPhase.set('idle');
    this.showLogs.set(false);
    this.hints.set([]);
    this.mentorMessages.set([greeting()]);
  }
}

/** "formatName("arthur", "pendragon")" a partir da lista JSON de argumentos. */
export function formatCall(functionName: string, inputJson: string): string {
  try {
    const args = JSON.parse(inputJson) as unknown[];
    return `${functionName}(${args.map(a => JSON.stringify(a)).join(', ')})`;
  } catch {
    return `${functionName}(${inputJson})`;
  }
}

function clockLabel(): string {
  return new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });
}

function greeting(): MentorChatMessage {
  return {
    id: 'saudacao',
    sender: 'mentor',
    text: 'Saudações, aventureiro! Se travar, posso abrir até 3 dicas para esta quest. Cada uma custa um pouco de ouro.',
    timestamp: clockLabel()
  };
}
