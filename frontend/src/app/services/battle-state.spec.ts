import { vi } from 'vitest';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';

import { BattleStateService, formatCall } from './battle-state';
import { CodeExecutionService } from './code-execution';
import { WalletService } from './wallet';
import { QuestDetail } from '../core/api/api.models';

const quest: QuestDetail = {
  id: 7,
  kind: 'Daily',
  date: '2026-12-16',
  difficulty: 'Easy',
  dayLevel: null,
  title: 'O Mensageiro do Rei',
  description: 'Formate nomes.',
  rules: [],
  restrictions: [],
  examples: [],
  publicTests: [{ order: 1, inputJson: '["arthur","pendragon"]', expectedJson: '"Arthur Pendragon"' }],
  hiddenTestCount: 3,
  starters: [
    { language: 'JavaScript', functionName: 'formatName', starterCode: 'function formatName() {}' },
    { language: 'Python', functionName: 'format_name', starterCode: 'def format_name():\n    pass' }
  ],
  hints: [{ order: 1, price: 3, unlocked: false, text: null }],
  goldReward: 10,
  playable: true,
  completed: false,
  startedAt: null,
  elapsedMs: 65_000,
  running: false,
  finalDurationMs: null,
  likes: 4,
  likedByMe: false,
  files: []
};

const project: QuestDetail = {
  ...quest,
  id: 9,
  kind: 'Weekly',
  difficulty: null,
  dayLevel: 1,
  starters: [{ language: 'JavaScript', functionName: 'countVowels', starterCode: 'module.exports = {};' }],
  files: [
    { path: 'src/vogais.js', content: 'module.exports = {};', editable: true },
    { path: 'src/texto.js', content: 'module.exports = { normalizar: t => t };', editable: false }
  ]
};

describe('BattleStateService', () => {
  let state: BattleStateService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    state = TestBed.inject(BattleStateService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    state.stopClock();
    http.verify();
  });

  function load(detail: QuestDetail = quest): void {
    state.load(detail.id);
    http.expectOne(`/api/v1/quests/${detail.id}`).flush(detail);
    if (detail.kind === 'Daily') {
      http.expectOne('/api/v1/quests/today').flush({ date: '2026-12-16', daily: [], weekly: null, week: [] });
    }
    http.expectOne(`/api/v1/quests/${detail.id}/start`).flush({
      questId: detail.id, startedAt: new Date().toISOString(), serverTime: new Date().toISOString(), elapsedMs: 65_000, running: false
    });
  }

  it('loads the quest, opens the solution file and resumes the server clock', () => {
    load();
    expect(state.quest()?.title).toBe('O Mensageiro do Rei');
    expect(state.language()).toBe('JavaScript');
    expect(state.openTabs()).toEqual(['solucao.js']);
    expect(state.currentCode()).toBe('function formatName() {}');
    expect(state.elapsedSeconds()).toBe(65);
    expect(state.likes()).toBe(4);
  });

  it('keeps one draft per language and saves it in the browser', () => {
    vi.useFakeTimers();
    load();
    state.updateCode('function formatName(a, b) { return a; }');
    expect(state.saveState()).toBe('saving');
    vi.advanceTimersByTime(600);
    expect(state.saveState()).toBe('saved');
    expect(localStorage.getItem('devmania.rascunho.quest.7.JavaScript.solucao.js')).toBe('function formatName(a, b) { return a; }');

    state.setLanguage('Python');
    expect(state.activePath()).toBe('solucao.py');
    expect(state.currentCode()).toContain('def format_name');

    state.setLanguage('JavaScript');
    expect(state.currentCode()).toBe('function formatName(a, b) { return a; }');

    state.resetCode();
    expect(state.currentCode()).toBe('function formatName() {}');
    vi.useRealTimers();
  });

  it('opens and closes file tabs; read-only files cannot be edited', () => {
    load(project);
    expect(state.isProject()).toBe(true);
    expect(state.openTabs()).toEqual(['src/vogais.js']);

    state.openFile('src/texto.js');
    expect(state.openTabs()).toEqual(['src/vogais.js', 'src/texto.js']);
    state.updateCode('mudou');
    expect(state.currentCode()).toBe('module.exports = { normalizar: t => t };');

    state.closeTab('src/texto.js');
    expect(state.activePath()).toBe('src/vogais.js');
  });

  it('test sends the code; a project sends its editable files', () => {
    load();
    state.updateCode('function formatName(a, b) { return `${a} ${b}`; }');
    TestBed.inject(CodeExecutionService).runPublicTests();

    const request = http.expectOne('/api/v1/quests/7/run');
    expect(request.request.body).toEqual({ code: 'function formatName(a, b) { return `${a} ${b}`; }', language: 'JavaScript', files: undefined });
    request.flush({ compileError: false, message: null, passedTests: 1, totalTests: 1, tests: [] });
    expect(state.allPublicTestsPassed()).toBe(true);
    expect(state.consoleOutput()?.action).toBe('Rodar');

    load(project);
    TestBed.inject(CodeExecutionService).runPublicTests();
    const projectRun = http.expectOne('/api/v1/quests/9/run');
    expect(projectRun.request.body.files).toEqual({ 'src/vogais.js': 'module.exports = {};' });
    projectRun.flush({ compileError: false, message: null, passedTests: 0, totalTests: 1, tests: [] });
  });

  it('a passing submit shows victory, freezes the clock on the final time and updates the balance', () => {
    load();
    TestBed.inject(CodeExecutionService).submitHiddenTests();
    expect(state.submitPhase()).toBe('processing');

    http.expectOne('/api/v1/quests/7/submit').flush({
      passed: true, compileError: false, message: null, passedTests: 4, totalTests: 4, tests: [],
      reward: { gold: 10, goldBalance: 60, durationSeconds: 90, hintsUsed: 0, goldSpentOnHints: 0, freeTrainingGranted: true },
      alreadyCompleted: false, finalDurationSeconds: 90, firstCompletion: true
    });

    expect(state.submitPhase()).toBe('victory');
    expect(state.lastRewardSummary()?.gold).toBe(10);
    expect(TestBed.inject(WalletService).coins()).toBe(60);
    expect(state.quest()?.completed).toBe(true);
    expect(state.elapsedSeconds()).toBe(90);
  });

  it('hides the timer and remembers it', () => {
    state.toggleTimer();
    expect(state.timerHidden()).toBe(true);
    expect(localStorage.getItem('devmania.cronometro.oculto')).toBe('1');
    state.toggleTimer();
    expect(state.timerHidden()).toBe(false);
  });

  it('likes the quest', () => {
    load();
    state.toggleLike();
    http.expectOne('/api/v1/quests/7/like').flush({ likes: 5, liked: true });
    expect(state.likes()).toBe(5);
    expect(state.likedByMe()).toBe(true);
  });

  it('buying a hint reveals the text and charges gold', () => {
    load();
    state.unlockHint(1);
    http.expectOne('/api/v1/quests/7/hints/1').flush({ order: 1, text: 'Separe por espaço.', price: 3, goldBalance: 47 });

    expect(state.hints()[0]).toEqual({ order: 1, price: 3, unlocked: true, text: 'Separe por espaço.' });
    expect(TestBed.inject(WalletService).coins()).toBe(47);
  });

  it('shows the API message when the quest fails to load', () => {
    state.load(99);
    http.expectOne('/api/v1/quests/99').flush(
      { title: 'Não encontrado', detail: 'Quest não encontrada.', code: 'quest_not_found' },
      { status: 404, statusText: 'Not Found' }
    );
    expect(state.loadError()).toBe('Quest não encontrada.');
  });

  it('formats the call shown in the tests tab', () => {
    expect(formatCall('formatName', '["arthur","pendragon"]')).toBe('formatName("arthur", "pendragon")');
    expect(formatCall('soma', '[[1,2],3]')).toBe('soma([1,2], 3)');
  });
});
