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
  startedAt: null
};

describe('BattleStateService', () => {
  let state: BattleStateService;
  let http: HttpTestingController;

  beforeEach(() => {
    state = TestBed.inject(BattleStateService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    state.stopClock();
    http.verify();
  });

  function load(): void {
    state.load(7);
    http.expectOne('/api/v1/quests/7').flush(quest);
    http.expectOne('/api/v1/quests/7/start').flush({ questId: 7, startedAt: new Date().toISOString(), serverTime: new Date().toISOString() });
  }

  it('loads the quest and starts the clock on the server', () => {
    load();
    expect(state.quest()?.title).toBe('O Mensageiro do Rei');
    expect(state.language()).toBe('JavaScript');
    expect(state.currentCode()).toBe('function formatName() {}');
    expect(state.startedAt()).not.toBeNull();
  });

  it('keeps one draft per language', () => {
    load();
    state.updateCode('function formatName(a, b) { return a; }');
    state.setLanguage('Python');
    expect(state.currentCode()).toContain('def format_name');

    state.setLanguage('JavaScript');
    expect(state.currentCode()).toBe('function formatName(a, b) { return a; }');

    state.resetCode();
    expect(state.currentCode()).toBe('function formatName() {}');
  });

  it('run sends the current code and language', () => {
    load();
    state.updateCode('function formatName(a, b) { return `${a} ${b}`; }');
    TestBed.inject(CodeExecutionService).runPublicTests();

    const request = http.expectOne('/api/v1/quests/7/run');
    expect(request.request.body).toEqual({ code: 'function formatName(a, b) { return `${a} ${b}`; }', language: 'JavaScript' });
    request.flush({ compileError: false, message: null, passedTests: 1, totalTests: 1, tests: [] });

    expect(state.allPublicTestsPassed()).toBe(true);
    expect(state.activeTab()).toBe('testes');
  });

  it('a passing submit shows victory and updates the balance', () => {
    load();
    TestBed.inject(CodeExecutionService).submitHiddenTests();
    expect(state.submitPhase()).toBe('processing');

    http.expectOne('/api/v1/quests/7/submit').flush({
      passed: true, compileError: false, message: null, passedTests: 4, totalTests: 4, tests: [],
      reward: { gold: 10, goldBalance: 60, durationSeconds: 90, hintsUsed: 0, goldSpentOnHints: 0, freeTrainingGranted: true },
      alreadyCompleted: false
    });

    expect(state.submitPhase()).toBe('victory');
    expect(state.lastRewardSummary()?.gold).toBe(10);
    expect(TestBed.inject(WalletService).coins()).toBe(60);
    expect(state.quest()?.completed).toBe(true);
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
