import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { QuestCarousel } from './quest-carousel';
import { QuestSummary } from '../../../../../../core/api/api.models';

function quest(id: number, title: string, difficulty: QuestSummary['difficulty'], completed = false): QuestSummary {
  return {
    id, title, difficulty, completed, kind: 'Daily', dayLevel: null, description: `Descrição ${id}`, example: null,
    goldReward: difficulty === 'Easy' ? 10 : difficulty === 'Medium' ? 20 : 40, hintPrice: 5
  } as QuestSummary;
}

const QUESTS = [quest(1, 'Soma dos pares', 'Easy'), quest(2, 'O mapa do tesouro', 'Medium'), quest(3, 'Labirinto', 'Hard', true)];

describe('QuestCarousel', () => {
  function render(quests = QUESTS) {
    // O jsdom é compartilhado entre os arquivos: um diálogo esquecido por outra spec bloquearia as setas.
    document.querySelectorAll('[aria-modal="true"]').forEach(node => node.remove());
    TestBed.configureTestingModule({ imports: [QuestCarousel], providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(QuestCarousel);
    fixture.componentRef.setInput('quests', quests);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const title = () => el.querySelector('.quest-carousel__slide[aria-hidden="false"] .card__title')!.textContent!.trim();
    return { fixture, el, title };
  }

  it('shows the old card: art, seal, gold, example and the Lutar button', () => {
    const { el, title } = render([{ ...QUESTS[0], example: { input: '[1,2,3,4]', output: '6' } } as QuestSummary, QUESTS[1]]);
    expect(title()).toBe('Soma dos pares');
    expect(el.querySelector('.quest-card__bg')!.getAttribute('src')).toContain('bg_quest_3');
    expect(el.querySelector('.card__seal')!.textContent!.trim()).toBe('Fácil');
    expect(el.querySelector('.card__gold')!.textContent).toContain('+10');
    expect(el.querySelector('.quest-card__io-line')!.textContent).toContain('[1,2,3,4] → 6');
    expect(el.querySelector('.card__start')!.getAttribute('href')).toBe('/batalha/1');
    expect(el.querySelector('.quest-card__start-img')!.getAttribute('src')).toContain('lutar_button.png');
  });

  it('moves the track as it passes', () => {
    const { fixture, el } = render();
    const track = () => (el.querySelector('.quest-carousel__track') as HTMLElement).style.transform;
    expect(track()).toContain('0%');
    (el.querySelectorAll<HTMLButtonElement>('.card__arrow')[1]).click();
    fixture.detectChanges();
    expect(track()).toContain('-100%');
  });

  it('passes by dragging past the threshold, and not with a small drag', () => {
    const { fixture, el, title } = render();
    const viewport = el.querySelector('.quest-carousel__viewport')!;
    const swipe = (from: number, to: number) => {
      viewport.dispatchEvent(Object.assign(new Event('pointerdown'), { clientX: from, pointerId: 1 }));
      viewport.dispatchEvent(Object.assign(new Event('pointermove'), { clientX: to, pointerId: 1 }));
      viewport.dispatchEvent(Object.assign(new Event('pointerup'), { clientX: to, pointerId: 1 }));
      fixture.detectChanges();
    };

    swipe(300, 280);
    expect(title()).toBe('Soma dos pares');
    swipe(300, 200);
    expect(title()).toBe('O mapa do tesouro');
    swipe(100, 220);
    expect(title()).toBe('Soma dos pares');
  });

  it('passes with the buttons, wrapping around', () => {
    const { fixture, el, title } = render();
    const [prev, next] = Array.from(el.querySelectorAll<HTMLButtonElement>('.card__arrow'));

    next.click();
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');
    expect(el.querySelector('.card__seal')!.textContent!.trim()).toBe('Médio');

    prev.click();
    prev.click();
    fixture.detectChanges();
    expect(title()).toBe('Labirinto');
  });

  it('passes with the keyboard arrows, but not while typing in a field', () => {
    const { fixture, title } = render();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }));
    fixture.detectChanges();
    expect(title()).toBe('Soma dos pares');

    const input = document.createElement('input');
    document.body.appendChild(input);
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    fixture.detectChanges();
    expect(title()).toBe('Soma dos pares');
    input.remove();
  });

  it('ignores a hidden aria-modal left in the page, but respects a visible one', () => {
    const { fixture, title } = render();
    const hidden = document.createElement('div');
    hidden.setAttribute('aria-modal', 'true');
    hidden.style.display = 'none';
    document.body.appendChild(hidden);
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');

    hidden.style.display = 'block';
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');
    hidden.remove();
  });

  it('marks the active dot in gold and jumps on click', () => {
    const { fixture, el, title } = render();
    const dots = () => Array.from(el.querySelectorAll<HTMLButtonElement>('.dot'));
    expect(dots().map(d => d.classList.contains('dot--active'))).toEqual([true, false, false]);

    dots()[2].click();
    fixture.detectChanges();
    expect(title()).toBe('Labirinto');
    expect(dots()[2].getAttribute('aria-current')).toBe('true');
    expect(dots()[0].classList.contains('dot--active')).toBe(false);
  });

  it('shows "Resolvida" and "Rever" for a solved quest', () => {
    const { el } = render([QUESTS[2]]);
    expect(el.querySelector('.card__done')!.textContent).toContain('Resolvida');
    const review = el.querySelector('.card__start--review')!;
    expect(review.textContent!.trim()).toBe('Rever');
    expect(review.getAttribute('href')).toBe('/quests/3/solucoes');
    expect(el.querySelector('.card__gold')).toBeNull();
  });
});
