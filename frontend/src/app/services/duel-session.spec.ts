import { TestBed } from '@angular/core/testing';
import { DuelSession, DuelVisualEvent, STYLE_STARTER } from './duel-session';
import { WalletService } from './wallet';
import { REALTIME_CHANNEL_FACTORY } from '../core/realtime/realtime-channel';
import { FakeRealtimeChannel } from '../testing/fake-realtime-channel';
import { DuelProblemView, FixRoundView, MatchRewardDto, MatchStateDto, StyleRoundView } from '../core/api/duel.models';

const ME = '11111111-1111-1111-1111-111111111111';
const OPP = '22222222-2222-2222-2222-222222222222';
const MATCH = '33333333-3333-3333-3333-333333333333';
const NOW = Date.parse('2026-12-17T15:00:00Z');

function problem(id: number, starter = `function solve${id}() {}`): DuelProblemView {
  return {
    id,
    title: `Problema ${id}`,
    description: 'Descrição',
    functionName: `solve${id}`,
    starterCode: starter,
    examples: [],
    difficulty: 'Easy',
    testCount: 5
  };
}

function project(variantId = 7): FixRoundView {
  return {
    variantId,
    title: 'Loja do ferreiro',
    description: 'Conserte o carrinho.',
    difficulty: 'Medium',
    files: [
      { path: 'precos.js', content: 'const a = 1;' },
      { path: 'carrinho.js', content: 'const b = 2;' }
    ],
    totalBugs: 3,
    testCount: 10
  };
}

function screen(templateId = 401): StyleRoundView {
  return {
    templateId,
    title: 'Cartão do herói',
    description: 'Copie o cartão.',
    difficulty: 'Medium',
    width: 480,
    height: 360,
    imageUrl: `/api/v1/style-templates/${templateId}/image`
  };
}

function iso(ms: number): string {
  return new Date(ms).toISOString();
}

function state(overrides: Partial<MatchStateDto> = {}): MatchStateDto {
  return {
    matchId: MATCH,
    kind: 'Ranked',
    league: 'Madeira',
    backgroundId: 'madeira',
    you: ME,
    round: 1,
    maxRounds: 3,
    players: [
      { userId: ME, displayName: 'Eu', avatarUrl: null, isBot: false, connected: true, roundsWon: 0, skipsLeft: 2, queuePosition: null, fixSolved: 0, styleSubmitted: false },
      { userId: OPP, displayName: 'Rival', avatarUrl: null, isBot: false, connected: true, roundsWon: 0, skipsLeft: 2, queuePosition: null, fixSolved: 0, styleSubmitted: false }
    ],
    problem: problem(1),
    roundStartedAt: iso(NOW),
    roundDeadline: iso(NOW + 600_000),
    serverTime: iso(NOW),
    skipRequest: null,
    draft: '',
    chat: [],
    finished: false,
    mode: 'Fit',
    fix: null,
    style: null,
    spectateHtml: null,
    ...overrides
  };
}

describe('DuelSession', () => {
  let channel: FakeRealtimeChannel;
  let session: DuelSession;
  let visuals: DuelVisualEvent[];

  async function connect(initial: MatchStateDto = state()): Promise<void> {
    channel.respond('JoinMatch', () => initial);
    await session.connect(MATCH);
  }

  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(NOW);
    channel = new FakeRealtimeChannel();
    TestBed.configureTestingModule({
      providers: [DuelSession, { provide: REALTIME_CHANNEL_FACTORY, useValue: () => channel }]
    });
    session = TestBed.inject(DuelSession);
    visuals = [];
    session.visualEvents.subscribe(e => visuals.push(e));
  });

  afterEach(() => {
    session.ngOnDestroy();
    vi.useRealTimers();
  });

  it('entra na partida e aplica o estado do JoinMatch', async () => {
    await connect(state({ draft: 'meu rascunho' }));

    expect(channel.started).toBe(true);
    expect(channel.calls('JoinMatch')[0].args).toEqual([MATCH]);
    expect(session.connection()).toBe('connected');
    expect(session.me()?.displayName).toBe('Eu');
    expect(session.opponent()?.displayName).toBe('Rival');
    expect(session.problem()?.id).toBe(1);
    expect(session.code()).toBe('meu rascunho');
    expect(session.isLive()).toBe(true);
  });

  it('usa o código inicial quando não há rascunho', async () => {
    await connect();
    expect(session.code()).toBe('function solve1() {}');
  });

  it('calcula o tempo restante pelo relógio do servidor, não pelo do navegador', async () => {
    // O relógio do navegador está 5 minutos adiantado em relação ao servidor.
    vi.setSystemTime(NOW + 5 * 60_000);
    await connect();
    expect(session.remainingMs()).toBe(600_000);

    vi.advanceTimersByTime(60_000);
    expect(session.remainingMs()).toBe(540_000);
  });

  it('RoundStarted de rodada nova troca o problema, reinicia o prazo e toca o embate', async () => {
    await connect();
    session.updateCode('rascunho da rodada 1');

    channel.emit('RoundStarted', {
      round: 2,
      problem: problem(2),
      startedAt: iso(NOW),
      deadline: iso(NOW + 600_000),
      serverTime: iso(NOW),
      reason: 'NewRound',
      score: { [ME]: 1, [OPP]: 0 }
    });

    expect(session.round()).toBe(2);
    expect(session.problem()?.id).toBe(2);
    expect(session.code()).toBe('function solve2() {}');
    expect(session.me()?.roundsWon).toBe(1);
    expect(session.remainingMs()).toBe(600_000);
    expect(visuals).toContainEqual({ type: 'clash', round: 2 });
  });

  it('troca de problema por tempo esgotado mostra só a faixa, sem embate', async () => {
    await connect();
    channel.emit('RoundStarted', {
      round: 1,
      problem: problem(9),
      startedAt: iso(NOW),
      deadline: iso(NOW + 600_000),
      serverTime: iso(NOW),
      reason: 'TimeUp',
      score: { [ME]: 0, [OPP]: 0 }
    });

    expect(visuals).toEqual([{ type: 'problemSwap', reason: 'TimeUp' }]);
    expect(session.notices().at(-1)?.text).toContain('cronômetro cheio');
  });

  async function passTest(): Promise<void> {
    channel.respond('Test', () => ({ passed: true, compileError: false, message: 'Passou nos testes públicos.', passedTests: 3, totalTests: 3, tests: [] }));
    await session.test();
  }

  it('Enviar só libera depois de passar no Testar com o código atual', async () => {
    await connect();
    session.updateCode('function solve1() { return 1; }');
    expect(session.canSubmit()).toBe(false);
    expect(session.submitBlock()).toBe('Rode Testar e passe nos testes públicos.');

    channel.respond('Test', () => ({ passed: false, compileError: false, message: '1 de 3 falhou.', passedTests: 2, totalTests: 3, tests: [] }));
    await session.test();
    expect(session.canSubmit()).toBe(false);

    await passTest();
    expect(session.canSubmit()).toBe(true);
    expect(session.submitBlock()).toBeNull();

    session.updateCode('function solve1() { return 2; }');
    expect(session.canSubmit()).toBe(false);
    expect(session.submitBlock()).toBe('O código mudou desde o último teste.');

    session.updateCode('function solve1() { return 1; }');
    expect(session.canSubmit()).toBe(true);

    await session.submit();
    expect(channel.calls('Submit').length).toBe(1);
    expect(session.submitBlock()).toBe('Aguardando a validação.');
  });

  it('fila de validação: envia, espera, é testado e recebe o resultado', async () => {
    await connect();
    session.updateCode('function solve1() { return 1; }');
    await passTest();

    await session.submit();
    expect(channel.calls('Submit')[0].args).toEqual([MATCH, 'function solve1() { return 1; }']);
    expect(session.canSubmit()).toBe(false);

    // O adversário estava na frente.
    channel.emit('ValidationQueued', { playerId: OPP, position: 1 });
    channel.emit('ValidationQueued', { playerId: ME, position: 2 });
    expect(session.mySubmission()).toEqual({ kind: 'queued', position: 2 });

    channel.emit('ValidationStarted', { playerId: OPP });
    expect(session.validating()).toBe(OPP);
    expect(session.mySubmission()).toEqual({ kind: 'queued', position: 1 });

    channel.emit('ValidationFinished', { playerId: OPP, passed: false });
    channel.emit('ValidationStarted', { playerId: ME });
    expect(session.mySubmission()).toEqual({ kind: 'validating' });

    channel.emit('ValidationResult', { passed: false, compileError: false, message: '1 de 5 testes falharam.', passedTests: 4, totalTests: 5, tests: [] });
    expect(session.mySubmission().kind).toBe('result');
    expect(session.canSubmit()).toBe(true);
  });

  it('envio recusado pelo servidor volta ao estado livre e mostra a mensagem', async () => {
    await connect();
    await passTest();
    channel.fail('Submit', 'Escreva o código antes de testar.');

    await session.submit();

    expect(session.mySubmission()).toEqual({ kind: 'idle' });
    expect(session.notices().at(-1)?.text).toBe('Escreva o código antes de testar.');
  });

  it('RoundWon atualiza o placar e toca a animação de vitória da rodada', async () => {
    await connect();
    channel.emit('RoundWon', { round: 1, winnerId: ME, score: { [ME]: 1, [OPP]: 0 } });

    expect(session.me()?.roundsWon).toBe(1);
    expect(visuals).toContainEqual({ type: 'roundResult', round: 1, youWon: true });
  });

  it('pulo: só depois de 30 s; o adversário responde; aceito, consome um pulo de quem pediu', async () => {
    await connect();
    expect(session.canRequestSkip()).toBe(false);

    vi.advanceTimersByTime(30_000);
    expect(session.canRequestSkip()).toBe(true);

    await session.requestSkip();
    expect(channel.calls('RequestSkip')).toHaveLength(1);

    channel.emit('SkipRequested', { requestedBy: ME, expiresAt: iso(NOW + 45_000) });
    expect(session.canRequestSkip()).toBe(false);
    expect(session.mustAnswerSkip()).toBe(false);

    channel.emit('SkipAnswered', { requestedBy: ME, accepted: true });
    expect(session.skipRequest()).toBeNull();
    expect(session.me()?.skipsLeft).toBe(1);
  });

  it('pedido de pulo do adversário: este jogador responde', async () => {
    await connect();
    channel.emit('SkipRequested', { requestedBy: OPP, expiresAt: iso(NOW + 15_000) });
    expect(session.mustAnswerSkip()).toBe(true);

    await session.answerSkip(false);
    expect(channel.calls('AnswerSkip')[0].args).toEqual([MATCH, false]);
  });

  it('queda do adversário: mostra a contagem de 30 s e some quando ele volta', async () => {
    await connect();
    channel.emit('OpponentDisconnected', { playerId: OPP, graceUntil: iso(NOW + 30_000) });

    expect(session.opponent()?.connected).toBe(false);
    expect(session.opponentGraceLeftMs()).toBe(30_000);
    expect(session.isLive()).toBe(true);

    channel.emit('OpponentReconnected', { playerId: OPP });
    expect(session.opponent()?.connected).toBe(true);
    expect(session.opponentGraceLeftMs()).toBeNull();
  });

  it('reconexão: entra de novo na partida e recupera o estado e o rascunho', async () => {
    await connect();
    session.updateCode('antes da queda');

    channel.simulateReconnecting();
    expect(session.connection()).toBe('reconnecting');
    expect(session.isLive()).toBe(false);

    channel.respond('JoinMatch', () =>
      state({ round: 2, problem: problem(2), draft: 'rascunho salvo no servidor' })
    );
    channel.simulateReconnected();
    await vi.waitFor(() => expect(session.connection()).toBe('connected'));

    expect(channel.calls('JoinMatch')).toHaveLength(2);
    expect(session.round()).toBe(2);
    expect(session.code()).toBe('rascunho salvo no servidor');
  });

  it('salva o rascunho a cada 3 s só quando o código mudou', async () => {
    await connect();
    vi.advanceTimersByTime(3_000);
    expect(channel.calls('SaveDraft')).toHaveLength(0);

    session.updateCode('novo código');
    vi.advanceTimersByTime(3_000);
    expect(channel.calls('SaveDraft')[0].args).toEqual([MATCH, 'novo código']);

    vi.advanceTimersByTime(3_000);
    expect(channel.calls('SaveDraft')).toHaveLength(1);
  });

  it('MatchEnded abre o pop-up e atualiza o saldo de ouro', async () => {
    await connect();
    const reward: MatchRewardDto = {
      matchId: MATCH,
      result: 'Victory',
      reason: 'RoundsWon',
      score: { [ME]: 2, [OPP]: 1 },
      gold: 30,
      goldBalance: 110,
      ratingVisible: false,
      ratingBefore: null,
      ratingAfter: null,
      ratingDelta: null,
      placement: null,
      bits: 100,
      bitsCounted: true
    };

    channel.emit('MatchEnded', reward);

    expect(session.finished()).toBe(true);
    expect(session.reward()).toEqual(reward);
    expect(session.isLive()).toBe(false);
    expect(TestBed.inject(WalletService).coins()).toBe(110);
    expect(visuals).toContainEqual({ type: 'matchEnd', reason: 'RoundsWon', result: 'Victory' });
  });

  it('chat: envia texto aparado e recebe as mensagens', async () => {
    await connect();
    expect(await session.sendChat('   ')).toBe(false);
    expect(await session.sendChat('  bom duelo 🤝 ')).toBe(true);
    expect(channel.calls('SendChat')[0].args).toEqual([MATCH, 'bom duelo 🤝']);

    channel.emit('ChatMessage', { fromUserId: OPP, displayName: 'Rival', text: 'GG', at: iso(NOW) });
    expect(session.chat().map(m => m.text)).toEqual(['GG']);
  });

  it('denúncia durante a partida vai pelo hub', async () => {
    await connect();
    const ok = await session.report('Offensive', 'xingou no chat');

    expect(ok).toBe(true);
    expect(channel.calls('Report')[0].args).toEqual([MATCH, 'Offensive', 'xingou no chat']);
  });

  it('desistir chama Forfeit no hub', async () => {
    await connect();
    await session.forfeit();
    expect(channel.calls('Forfeit')[0].args).toEqual([MATCH]);
  });

  describe('Fix', () => {
    const fixState = (overrides: Partial<MatchStateDto> = {}) =>
      state({ mode: 'Fix', problem: null, fix: project(), league: 'Safira', ...overrides });

    it('opens the first file and sends the whole project as JSON', async () => {
      await connect(fixState());

      expect(session.isFix()).toBe(true);
      expect(session.isLive()).toBe(true);
      expect(session.filePaths()).toEqual(['carrinho.js', 'precos.js']);
      expect(session.activeFile()).toBe('carrinho.js');
      expect(session.editorValue()).toBe('const b = 2;');

      session.updateCode('const b = 3;');
      expect(JSON.parse(session.code())).toEqual({ 'precos.js': 'const a = 1;', 'carrinho.js': 'const b = 3;' });
    });

    it('switches files and reloads the editor', async () => {
      await connect(fixState());
      const version = session.codeVersion();

      session.selectFile('precos.js');

      expect(session.editorValue()).toBe('const a = 1;');
      expect(session.codeVersion()).toBe(version + 1);
    });

    it('restores the saved draft when it has the same files', async () => {
      const draft = JSON.stringify({ 'precos.js': 'editado', 'carrinho.js': 'const b = 2;' });
      await connect(fixState({ draft }));

      session.selectFile('precos.js');
      expect(session.editorValue()).toBe('editado');
    });

    it('ignores a draft from another project', async () => {
      await connect(fixState({ draft: JSON.stringify({ 'outro.js': 'x' }) }));
      expect(JSON.parse(session.code())).toEqual({ 'precos.js': 'const a = 1;', 'carrinho.js': 'const b = 2;' });
    });

    it('submits without a queue and shows each player progress', async () => {
      await connect(fixState());
      channel.respond('Submit', () => undefined);
      await passTest();

      await session.submit();
      expect(session.mySubmission().kind).toBe('validating');
      expect(channel.calls('Submit')[0].args).toEqual([MATCH, session.code()]);

      channel.emit('FixProgress', { playerId: OPP, solved: 2, total: 3 });
      expect(session.opponent()?.fixSolved).toBe(2);
      expect(session.me()?.fixSolved).toBe(0);
    });

    it('a new round loads the new project and resets the progress', async () => {
      await connect(fixState());
      channel.emit('FixProgress', { playerId: ME, solved: 1, total: 3 });

      channel.emit('RoundStarted', {
        round: 2, problem: null, fix: { ...project(8), files: [{ path: 'novo.js', content: 'x' }] },
        startedAt: iso(NOW), deadline: iso(NOW + 600_000), serverTime: iso(NOW), reason: 'NewRound', score: { [ME]: 1, [OPP]: 0 }
      });

      expect(session.fix()?.variantId).toBe(8);
      expect(session.filePaths()).toEqual(['novo.js']);
      expect(session.me()?.fixSolved).toBe(0);
    });
  });

  describe('Style', () => {
    const styleState = (overrides: Partial<MatchStateDto> = {}) =>
      state({ mode: 'Style', problem: null, style: screen(), league: 'Rubi', ...overrides });

    it('starts from the HTML template and edits in HTML', async () => {
      await connect(styleState());

      expect(session.isStyle()).toBe(true);
      expect(session.isLive()).toBe(true);
      expect(session.editorLanguage()).toBe('html');
      expect(session.code()).toBe(STYLE_STARTER);
    });

    it('submits once: after StyleSubmitted it cannot submit again', async () => {
      await connect(styleState());
      channel.respond('Submit', () => undefined);
      session.updateCode('<p>minha tela</p>');

      await session.submit();
      expect(channel.calls('Submit')[0].args).toEqual([MATCH, '<p>minha tela</p>']);

      channel.emit('StyleSubmitted', { playerId: ME, at: iso(NOW) });
      expect(session.me()?.styleSubmitted).toBe(true);
      expect(session.canSubmit()).toBe(false);
    });

    it('shows the opponent screen after submitting', async () => {
      await connect(styleState({ spectateHtml: '<p>rival</p>' }));
      expect(session.spectateHtml()).toBe('<p>rival</p>');

      channel.emit('SpectateSnapshot', { playerId: OPP, html: '<p>rival 2</p>' });
      expect(session.spectateHtml()).toBe('<p>rival 2</p>');
    });

    it('blocks submissions while evaluating and keeps the scores', async () => {
      await connect(styleState());

      channel.emit('StyleEvaluating', { round: 1 });
      expect(session.canSubmit()).toBe(false);

      channel.emit('StyleScores', { round: 1, scores: { [ME]: 82, [OPP]: 64 } });
      expect(session.styleEvaluating()).toBe(false);
      expect(session.styleScores()?.scores[ME]).toBe(82);
    });

    it('a new screen resets the editor and the spectating', async () => {
      await connect(styleState({ spectateHtml: '<p>rival</p>' }));
      channel.emit('StyleSubmitted', { playerId: ME, at: iso(NOW) });

      channel.emit('RoundStarted', {
        round: 2, problem: null, fix: null, style: screen(402),
        startedAt: iso(NOW), deadline: iso(NOW + 720_000), serverTime: iso(NOW), reason: 'NewRound', score: { [ME]: 1, [OPP]: 0 }
      });

      expect(session.style()?.templateId).toBe(402);
      expect(session.spectateHtml()).toBeNull();
      expect(session.me()?.styleSubmitted).toBe(false);
      expect(session.code()).toBe(STYLE_STARTER);
    });
  });
});
