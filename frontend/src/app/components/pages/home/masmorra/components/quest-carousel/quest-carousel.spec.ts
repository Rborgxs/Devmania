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
    const titles = () => Array.from(el.querySelectorAll('.quest__title')).map(t => t.textContent!.trim());
    return { fixture, el, titles };
  }

  const SIX = [...QUESTS, quest(4, 'Torre de Hanói', 'Hard'), quest(5, 'Ponte', 'Easy'), quest(6, 'Cifra', 'Medium')];

  it('shows the three daily quests side by side, each with seal, title, description, gold and "Entrar na quest"', () => {
    const { el, titles } = render();
    const cards = Array.from(el.querySelectorAll<HTMLElement>('.quest'));
    expect(cards.length).toBe(3);
    expect(titles()).toEqual(['Soma dos pares', 'O mapa do tesouro', 'Labirinto']);
    expect(cards.map(c => c.querySelector('.quest__seal')!.textContent!.trim())).toEqual(['Fácil', 'Média', 'Difícil']);
    expect(cards[0].querySelector('.quest__bg')!.getAttribute('src')).toContain('bg_quest_3');
    expect(cards[0].querySelector('.quest__description')!.textContent).toContain('Descrição 1');
    expect(cards[0].querySelector('.card__gold')!.textContent).toContain('10 de ouro');
    const start = cards[0].querySelector('.quest__start')!;
    expect(start.textContent!.trim()).toBe('Entrar na quest');
    expect(start.getAttribute('href')).toBe('/batalha/1');
    // Com até 3 quests não há carrossel.
    expect(el.querySelector('.carousel__nav')).toBeNull();
  });

  it('shows "Resolvida" and "Rever" for a solved quest', () => {
    const { el } = render([QUESTS[2]]);
    expect(el.querySelector('.card__done')!.textContent).toContain('Resolvida');
    const review = el.querySelector('.card__start--review')!;
    expect(review.textContent!.trim()).toBe('Rever');
    expect(review.getAttribute('href')).toBe('/quests/3/solucoes');
    expect(el.querySelector('.card__gold')).toBeNull();
  });

  it('with more than three, pages 3 by 3 with the arrows, wrapping around, and the dots', () => {
    const { fixture, el, titles } = render(SIX);
    expect(titles()).toEqual(['Soma dos pares', 'O mapa do tesouro', 'Labirinto']);
    const [prev, next] = Array.from(el.querySelectorAll<HTMLButtonElement>('.carousel__arrow'));

    next.click();
    fixture.detectChanges();
    expect(titles()).toEqual(['Torre de Hanói', 'Ponte', 'Cifra']);
    next.click();
    fixture.detectChanges();
    expect(titles()[0]).toBe('Soma dos pares');

    prev.click();
    fixture.detectChanges();
    expect(titles()[0]).toBe('Torre de Hanói');

    const dots = Array.from(el.querySelectorAll<HTMLButtonElement>('.dot'));
    expect(dots.length).toBe(2);
    dots[0].click();
    fixture.detectChanges();
    expect(titles()[0]).toBe('Soma dos pares');
    expect(dots[0].getAttribute('aria-current')).toBe('true');
  });

  it('pages with a swipe past the threshold, and not with a small one', () => {
    const { fixture, el, titles } = render(SIX);
    const grid = el.querySelector('.carousel__grid')!;
    const swipe = (from: number, to: number) => {
      grid.dispatchEvent(Object.assign(new Event('pointerdown'), { clientX: from, pointerId: 1 }));
      grid.dispatchEvent(Object.assign(new Event('pointerup'), { clientX: to, pointerId: 1 }));
      fixture.detectChanges();
    };
    swipe(300, 280);
    expect(titles()[0]).toBe('Soma dos pares');
    swipe(300, 200);
    expect(titles()[0]).toBe('Torre de Hanói');
  });

  it('pages with the keyboard arrows, but not while typing or with a visible pop-up', () => {
    const { fixture, titles } = render(SIX);
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();
    expect(titles()[0]).toBe('Torre de Hanói');

    const input = document.createElement('input');
    document.body.appendChild(input);
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    fixture.detectChanges();
    expect(titles()[0]).toBe('Torre de Hanói');
    input.remove();

    const modal = document.createElement('div');
    modal.setAttribute('aria-modal', 'true');
    document.body.appendChild(modal);
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();
    expect(titles()[0]).toBe('Torre de Hanói');
    modal.remove();
  });

  it('leaves the arrow keys alone with only three quests', () => {
    render();
    const event = new KeyboardEvent('keydown', { key: 'ArrowRight', cancelable: true });
    document.dispatchEvent(event);
    expect(event.defaultPrevented).toBe(false);
  });
});
