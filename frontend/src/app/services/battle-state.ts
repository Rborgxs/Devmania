import { Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { PracticeApi } from '../core/api/practice-api';
import { AcademyApi } from '../core/api/academy-api';
import { TrainingSession, TrainingSubmitResponse } from '../core/api/academy.models';
import {
  Difficulty,
  HintDto,
  ProgrammingLanguage,
  QuestDetail,
  RunResponse,
  StarterDto,
  SubmitResponse,
  TestResult,
  TodayResponse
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

export type InfoTab = 'problema' | 'pasta' | 'testes' | 'chat';
export type SubmitPhase = 'idle' | 'processing' | 'victory' | 'reward';

export interface PublicTestView {
  order: number;
  call: string;
  expected: string;
  result: TestResult | null;
}

// Um arquivo do editor: o da solução (quest de um arquivo) ou os do desafio em projeto.
export interface EditorFile {
  path: string;
  editable: boolean;
  original: string;
}

export const LANGUAGE_LABELS: Record<ProgrammingLanguage, string> = {
  JavaScript: 'JavaScript',
  Python: 'Python',
  CSharp: 'C#'
};

export const LANGUAGE_SHORT: Record<ProgrammingLanguage, string> = {
  JavaScript: 'JS',
  Python: 'PY',
  CSharp: 'C#'
};

const EXTENSION: Record<ProgrammingLanguage, string> = { JavaScript: 'js', Python: 'py', CSharp: 'cs' };
export const DIFFICULTY_ORDER: Difficulty[] = ['Easy', 'Medium', 'Hard'];
const TIMER_HIDDEN_KEY = 'devmania.cronometro.oculto';
const SAVE_DELAY_MS = 500;

// O que o terminal mostra: o último Testar ou Rodar / Enviar.
export interface ConsoleOutput {
  action: 'Rodar' | 'Debug' | 'Verificar';
  pending: boolean;
  response: RunResponse | SubmitResponse | null;
  error: string | null;
  at: string;
}

// Começo da Academia: a tela do prédio dentro do mapa, com a lista de assuntos.
export const ACADEMY_HOME = '/mundo?predio=academia';

@Injectable({ providedIn: 'root' })
export class BattleStateService {
  private readonly api = inject(PracticeApi);
  private readonly academy = inject(AcademyApi);
  private readonly wallet = inject(WalletService);
  private readonly auth = inject(AuthService);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly quest = signal<QuestDetail | null>(null);
  readonly loading = signal(false);
  readonly loadError = signal<string | null>(null);
  readonly actionError = signal<string | null>(null);

  readonly activeTab = signal<InfoTab>('problema');
  readonly isWeeklyChallenge = computed(() => this.quest()?.kind === 'Weekly');

  // ---------- Treino da Academia (a mesma tela, sem ouro nem dicas) ----------
  // Para onde o treino volta: a Academia dentro do mapa (o começo, com os assuntos). Troca o treino no histórico
  // (replaceUrl): o "Voltar" de lá não reabre o treino.
  readonly training = signal<TrainingSession | null>(null);
  readonly trainingOrder = signal(1);
  readonly trainingResult = signal<TrainingSubmitResponse | null>(null);
  readonly trainingProblemId = computed(() => {
    const session = this.training();
    return session?.items.find(i => i.order === this.trainingOrder())?.problemId ?? null;
  });

  // ---------- Dificuldade: as diárias de hoje, para as setas do header ----------
  readonly today = signal<TodayResponse | null>(null);
  readonly dailyByDifficulty = computed(() => {
    const map = new Map<Difficulty, number>();
    for (const quest of this.today()?.daily ?? []) {
      if (quest.difficulty) map.set(quest.difficulty, quest.id);
    }
    return map;
  });

  // ---------- Linguagem e arquivos ----------
  readonly language = signal<ProgrammingLanguage>('JavaScript');
  readonly languages = computed<ProgrammingLanguage[]>(() => this.quest()?.starters.map(s => s.language) ?? []);
  readonly starter = computed<StarterDto | null>(
    () => this.quest()?.starters.find(s => s.language === this.language()) ?? null
  );
  readonly isProject = computed(() => (this.quest()?.files.length ?? 0) > 0);

  readonly files = computed<EditorFile[]>(() => {
    const quest = this.quest();
    if (!quest) return [];
    if (quest.files.length) {
      return quest.files.map(f => ({ path: f.path, editable: f.editable, original: f.content }));
    }
    return [{ path: `solucao.${EXTENSION[this.language()]}`, editable: true, original: this.starter()?.starterCode ?? '' }];
  });

  readonly openTabs = signal<string[]>([]);
  readonly activePath = signal<string | null>(null);
  readonly activeFile = computed(() => this.files().find(f => f.path === this.activePath()) ?? null);

  // Rascunhos por linguagem e arquivo; salvos no navegador por quest.
  private readonly drafts = signal<Record<string, string>>({});
  readonly currentCode = computed(() => {
    const file = this.activeFile();
    return file ? this.codeOf(file.path) : '';
  });
  // Muda quando o código vem de fora (quest, linguagem, aba, restaurar): o editor recarrega o texto.
  readonly codeVersion = signal(0);
  readonly saveState = signal<'saved' | 'saving'>('saved');
  private saveTimer?: ReturnType<typeof setTimeout>;

  // ---------- Cronômetro (o servidor é a autoridade) ----------
  private readonly elapsedBase = signal(0);
  private readonly clockRunning = signal(false);
  private readonly receivedAt = signal(Date.now());
  readonly now = signal(Date.now());
  readonly elapsedSeconds = computed(() => {
    const running = this.clockRunning() ? Math.max(0, this.now() - this.receivedAt()) : 0;
    return Math.floor((this.elapsedBase() + running) / 1000);
  });
  readonly timerHidden = signal(false);
  private clock?: ReturnType<typeof setInterval>;

  // ---------- Curtir a quest ----------
  readonly likes = signal(0);
  readonly likedByMe = signal(false);

  // ---------- Testar ----------
  readonly running = signal(false);
  readonly showLogs = signal(false);
  readonly lastRun = signal<RunResponse | null>(null);
  readonly consoleOutput = signal<ConsoleOutput | null>(null);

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

  // ---------- Rodar / Enviar ----------
  readonly submitPhase = signal<SubmitPhase>('idle');
  readonly lastSubmit = signal<SubmitResponse | null>(null);
  readonly lastRewardSummary = computed(() => this.lastSubmit()?.reward ?? null);

  // ---------- Dicas e chat do mestre ----------
  readonly hints = signal<HintDto[]>([]);
  readonly buyingHint = signal<number | null>(null);
  readonly hintsClosed = computed(() => this.training() !== null || this.quest()?.completed === true || !this.quest()?.playable);

  readonly mentorMessages = signal<MentorChatMessage[]>([greeting()]);

  constructor() {
    if (this.isBrowser) {
      this.timerHidden.set(localStorage.getItem(TIMER_HIDDEN_KEY) === '1');
    }
  }

  load(questId: number): void {
    this.reset();
    this.loading.set(true);

    this.api.quest(questId).subscribe({
      next: quest => {
        this.quest.set(quest);
        this.hints.set(quest.hints);
        this.likes.set(quest.likes);
        this.likedByMe.set(quest.likedByMe);
        const preferred = this.auth.player()?.preferredLanguage;
        const available = quest.starters.map(s => s.language);
        this.language.set(preferred && available.includes(preferred) ? preferred : available[0] ?? 'JavaScript');
        this.restoreDrafts();
        this.openDefaultTab();
        this.loading.set(false);
        this.startClock(quest.elapsedMs, quest.running);

        if (quest.kind === 'Daily') {
          this.api.today().subscribe({ next: today => this.today.set(today), error: () => undefined });
        }
        if (quest.playable && !quest.completed) {
          this.api.start(questId).subscribe({
            next: started => this.startClock(started.elapsedMs, started.running),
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

  loadTraining(sessionId: string, order: number | null = null): void {
    this.reset();
    this.loading.set(true);
    this.academy.session(sessionId).subscribe({
      next: session => {
        this.training.set(session);
        const first = session.items.find(i => !i.solved)?.order ?? 1;
        this.loading.set(false);
        this.selectTrainingItem(order ?? first);
      },
      error: err => {
        this.loadError.set(toApiError(err).message);
        this.loading.set(false);
      }
    });
  }

  selectTrainingItem(order: number): void {
    const session = this.training();
    const item = session?.items.find(i => i.order === order);
    if (!session || !item) return;

    this.stopClock();
    this.trainingOrder.set(order);
    this.trainingResult.set(null);
    this.lastRun.set(null);
    this.lastSubmit.set(null);
    this.consoleOutput.set(null);
    this.submitPhase.set('idle');
    this.activeTab.set('problema');
    this.language.set('JavaScript');
    this.quest.set({
      id: item.problemId,
      kind: 'Daily',
      date: session.startedAt,
      difficulty: session.difficulty,
      dayLevel: null,
      title: item.title,
      description: item.description,
      rules: [],
      restrictions: [],
      examples: item.examples,
      publicTests: item.publicTests,
      hiddenTestCount: item.hiddenTestCount,
      starters: [{ language: 'JavaScript', functionName: item.functionName, starterCode: item.starterCode }],
      hints: [],
      goldReward: 0,
      playable: true,
      completed: item.solved,
      startedAt: item.startedAt,
      elapsedMs: item.startedAt ? Math.max(0, Date.now() - new Date(item.startedAt).getTime()) : 0,
      running: !item.solved,
      finalDurationMs: null,
      likes: 0,
      likedByMe: false,
      files: []
    });
    this.restoreDrafts();
    this.openDefaultTab();
    this.startClock(this.quest()!.elapsedMs, !item.solved);
  }

  setTrainingResult(result: TrainingSubmitResponse): void {
    this.trainingResult.set(result);
    this.lastSubmit.set({ ...result, reward: null, alreadyCompleted: false });
    if (result.passed) {
      const order = this.trainingOrder();
      this.training.update(s => (s ? {
        ...s,
        finishedAt: result.sessionFinished ? new Date().toISOString() : s.finishedAt,
        items: s.items.map(i => (i.order === order ? { ...i, solved: true } : i))
      } : s));
      this.quest.update(q => (q ? { ...q, completed: true } : q));
      this.stopClock();
    }
  }

  setActiveTab(tab: InfoTab): void {
    this.activeTab.set(tab);
  }

  setLanguage(language: ProgrammingLanguage): void {
    this.language.set(language);
    this.lastRun.set(null);
    this.restoreDrafts();
    this.openDefaultTab();
  }

  // ---------- Abas do editor ----------

  openFile(path: string): void {
    if (!this.files().some(f => f.path === path)) return;
    this.openTabs.update(tabs => (tabs.includes(path) ? tabs : [...tabs, path]));
    this.activePath.set(path);
    this.codeVersion.update(v => v + 1);
  }

  closeTab(path: string): void {
    const tabs = this.openTabs().filter(p => p !== path);
    this.openTabs.set(tabs);
    if (this.activePath() === path) {
      this.activePath.set(tabs[tabs.length - 1] ?? null);
      this.codeVersion.update(v => v + 1);
    }
  }

  codeOf(path: string): string {
    const file = this.files().find(f => f.path === path);
    return this.drafts()[this.draftKey(path)] ?? file?.original ?? '';
  }

  // Projeto: os arquivos editáveis que vão no envio.
  editedFiles(): Record<string, string> {
    return Object.fromEntries(this.files().filter(f => f.editable).map(f => [f.path, this.codeOf(f.path)]));
  }

  // Quest de um arquivo: o código da solução.
  solutionCode(): string {
    const main = this.files().find(f => f.editable);
    return main ? this.codeOf(main.path) : '';
  }

  updateCode(code: string): void {
    const file = this.activeFile();
    if (!file?.editable) return;
    const key = this.draftKey(file.path);
    this.drafts.update(drafts => ({ ...drafts, [key]: code }));
    this.saveState.set('saving');
    clearTimeout(this.saveTimer);
    this.saveTimer = setTimeout(() => {
      if (this.isBrowser) localStorage.setItem(this.storageKey(file.path), code);
      this.saveState.set('saved');
    }, SAVE_DELAY_MS);
  }

  resetCode(): void {
    const file = this.activeFile();
    if (!file?.editable) return;
    const key = this.draftKey(file.path);
    this.drafts.update(drafts => {
      const copy = { ...drafts };
      delete copy[key];
      return copy;
    });
    if (this.isBrowser) localStorage.removeItem(this.storageKey(file.path));
    this.codeVersion.update(v => v + 1);
  }

  // ---------- Cronômetro, curtida e resultados ----------

  toggleTimer(): void {
    const hidden = !this.timerHidden();
    this.timerHidden.set(hidden);
    if (this.isBrowser) localStorage.setItem(TIMER_HIDDEN_KEY, hidden ? '1' : '0');
  }

  toggleLike(): void {
    const quest = this.quest();
    if (!quest || this.training()) return;
    this.api.like(quest.id).subscribe({
      next: response => {
        this.likes.set(response.likes);
        this.likedByMe.set(response.liked);
      },
      error: err => this.actionError.set(toApiError(err).message)
    });
  }

  // Sair da tela sem resolver congela o cronômetro no servidor (keepalive: vale até no fechamento da aba).
  pause(): void {
    const quest = this.quest();
    const token = this.auth.token();
    if (!this.isBrowser || !quest || this.training() || quest.completed || !token) return;
    void fetch(this.api.pauseUrl(quest.id), {
      method: 'POST',
      keepalive: true,
      headers: { Authorization: `Bearer ${token}` }
    }).catch(() => undefined);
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
      if (result.finalDurationSeconds != null) {
        this.startClock(result.finalDurationSeconds * 1000, false);
      } else {
        this.stopClock();
      }
    }
  }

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
    if (this.clockRunning()) {
      this.elapsedBase.set(this.elapsedBase() + Math.max(0, Date.now() - this.receivedAt()));
    }
    this.clockRunning.set(false);
    clearInterval(this.clock);
    this.clock = undefined;
  }

  private startClock(elapsedMs: number, running: boolean): void {
    this.elapsedBase.set(elapsedMs);
    this.receivedAt.set(Date.now());
    this.now.set(Date.now());
    this.clockRunning.set(running);
    if (!this.isBrowser) return;
    clearInterval(this.clock);
    this.clock = running ? setInterval(() => this.now.set(Date.now()), 1000) : undefined;
  }

  private openDefaultTab(): void {
    const main = this.files().find(f => f.editable) ?? this.files()[0];
    this.openTabs.set(main ? [main.path] : []);
    this.activePath.set(main?.path ?? null);
    this.codeVersion.update(v => v + 1);
  }

  private restoreDrafts(): void {
    if (!this.isBrowser) return;
    const drafts: Record<string, string> = { ...this.drafts() };
    for (const file of this.files().filter(f => f.editable)) {
      const saved = localStorage.getItem(this.storageKey(file.path));
      if (saved !== null) drafts[this.draftKey(file.path)] = saved;
    }
    this.drafts.set(drafts);
    this.saveState.set('saved');
  }

  private draftKey(path: string): string {
    return `${this.language()}|${path}`;
  }

  private storageKey(path: string): string {
    const training = this.training();
    const owner = training ? `treino.${training.id}.${this.trainingOrder()}` : `quest.${this.quest()?.id}`;
    return `devmania.rascunho.${owner}.${this.language()}.${path}`;
  }

  private reset(): void {
    this.stopClock();
    clearTimeout(this.saveTimer);
    this.training.set(null);
    this.trainingResult.set(null);
    this.trainingOrder.set(1);
    this.quest.set(null);
    this.today.set(null);
    this.loadError.set(null);
    this.actionError.set(null);
    this.activeTab.set('problema');
    this.drafts.set({});
    this.openTabs.set([]);
    this.activePath.set(null);
    this.elapsedBase.set(0);
    this.lastRun.set(null);
    this.lastSubmit.set(null);
    this.consoleOutput.set(null);
    this.submitPhase.set('idle');
    this.showLogs.set(false);
    this.hints.set([]);
    this.likes.set(0);
    this.likedByMe.set(false);
    this.mentorMessages.set([greeting()]);
  }
}

export function formatCall(functionName: string, inputJson: string): string {
  try {
    const args = JSON.parse(inputJson) as unknown[];
    return `${functionName}(${args.map(a => JSON.stringify(a)).join(', ')})`;
  } catch {
    return `${functionName}(${inputJson})`;
  }
}

export function clockLabel(): string {
  return new Date().toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit', second: '2-digit' });
}

function greeting(): MentorChatMessage {
  return {
    id: 'saudacao',
    sender: 'mentor',
    text: 'Saudações, aventureiro! Escolha uma pergunta abaixo ou abra uma dica (até 3 por quest, pagas em ouro).',
    timestamp: clockLabel()
  };
}
