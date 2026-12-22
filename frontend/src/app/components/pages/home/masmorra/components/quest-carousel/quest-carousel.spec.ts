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
    const title = () => el.querySelector('.card__title')!.textContent!.trim();
    return { fixture, el, title };
  }

  it('shows the seal, the position, the gold and the quest link', () => {
    const { el, title } = render();
    expect(title()).toBe('Soma dos pares');
    expect(el.querySelector('.card__seal')!.textContent!.trim()).toBe('FÁCIL');
    expect(el.querySelector('.card__count')!.textContent!.trim()).toBe('1 de 3');
    expect(el.querySelector('.card__gold')!.textContent).toContain('+10');
    expect(el.querySelector('.card__start')!.getAttribute('href')).toBe('/batalha/1');
  });

  it('passes with the buttons, wrapping around', () => {
    const { fixture, el, title } = render();
    const [prev, next] = Array.from(el.querySelectorAll<HTMLButtonElement>('.card__arrow'));

    next.click();
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');
    expect(el.querySelector('.card__seal')!.textContent!.trim()).toBe('MÉDIA');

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
