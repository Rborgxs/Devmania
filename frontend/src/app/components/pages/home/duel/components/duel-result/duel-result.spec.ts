import { TestBed } from '@angular/core/testing';
import { DuelResult } from './duel-result';
import { DuelSession } from '../../../../../../services/duel-session';
import { MatchRewardDto } from '../../../../../../core/api/duel.models';
import { ME, OPPONENT, duelState } from '../../../../../../testing/duel-state';

function reward(overrides: Partial<MatchRewardDto> = {}): MatchRewardDto {
  return {
    matchId: 'match-1', result: 'Victory', reason: 'RoundsWon', score: { [ME]: 2, [OPPONENT]: 0 }, gold: 30, goldBalance: 130,
    ratingVisible: true, ratingBefore: 812, ratingAfter: 830, ratingDelta: 18, placement: null, bits: 125, bitsCounted: true,
    opponentId: OPPONENT, opponentRatingDelta: -18, ...overrides
  };
}

describe('DuelResult', () => {
  function setup(result: MatchRewardDto, kind: 'Ranked' | 'Friendly' = 'Ranked') {
    TestBed.configureTestingModule({ imports: [DuelResult], providers: [DuelSession] });
    const fixture = TestBed.createComponent(DuelResult);
    const session = fixture.debugElement.injector.get(DuelSession);
    session.applyState(duelState({ kind }));
    session.reward.set(result);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    return {
      el,
      scene: () => el.querySelector('.scene') as HTMLElement | null,
      band: (side: 'top' | 'bottom') => el.querySelector(`.band--${side}`)!.getAttribute('data-state')
    };
  }

  it('victory: my band shines, the opponent band is grey, seals and the plaque numbers', () => {
    const { scene, band, el } = setup(reward());
    expect(scene()!.getAttribute('data-variant')).toBe('result');
    expect(band('bottom')).toBe('winner');
    expect(band('top')).toBe('loser');
    expect(el.querySelector('.seal--bottom')!.textContent).toContain('▲18');
    expect(el.querySelector('.seal--top')!.textContent).toContain('▼18');
    const plaque = el.querySelector('.plaque')!.textContent!;
    expect(plaque).toContain('2 × 0');
    expect(plaque).toContain('+125');
    expect(plaque).toContain('+30');
    expect(el.textContent).not.toMatch(/Vitória|Derrota/);
  });

  it('defeat is the same scene with the sides swapped', () => {
    const { band } = setup(reward({ result: 'Defeat', score: { [ME]: 0, [OPPONENT]: 2 }, ratingDelta: -18, opponentRatingDelta: 18, gold: 10 }));
    expect(band('bottom')).toBe('loser');
    expect(band('top')).toBe('winner');
  });

  it('guild duel: no rating seals and no bits', () => {
    const { el } = setup(reward({ ratingDelta: null, opponentRatingDelta: null, bits: 0, bitsCounted: false, gold: 0 }), 'Friendly');
    expect(el.querySelector('.seal')).toBeNull();
    expect(el.querySelector('[aria-label$="bits"]')).toBeNull();
  });

  it('forfeit: the quitter band fades with a white flag; the seal only when it counted', () => {
    const first = setup(reward({ reason: 'Forfeit', ratingDelta: null, opponentRatingDelta: null, gold: 0 }));
    expect(first.scene()!.getAttribute('data-variant')).toBe('forfeit');
    expect(first.band('top')).toBe('quitter');
    expect(first.el.querySelector('.white-flag--top')).not.toBeNull();
    expect(first.el.querySelector('.seal')).toBeNull();
    TestBed.resetTestingModule();

    const counted = setup(reward({ result: 'Defeat', reason: 'Disconnected', ratingDelta: -20, opponentRatingDelta: 20 }));
    expect(counted.band('bottom')).toBe('quitter');
    expect(counted.el.querySelector('.seal--bottom')!.textContent).toContain('▼20');
  });

  it('placement keeps the result card', () => {
    const { scene, el } = setup(reward({ result: 'PlacementCompleted', reason: 'PlacementCompleted', placement: { points: 75, league: 'Madeira', division: 1, solved: ['Easy'] } }));
    expect(scene()).toBeNull();
    expect(el.textContent).toContain('Madeira 1');
  });
});
