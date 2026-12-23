import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AUTOPLAY_MS, QuestCarousel } from './quest-carousel';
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
    const title = () => el.querySelector('.quest__title')!.textContent!.trim();
    return { fixture, el, title };
  }

  it('shows one quest at a time in the wide card of the weekly challenge: kicker with difficulty, big title, description, gold and "Entrar na quest"', () => {
    const { el, title } = render();
    expect(el.querySelectorAll('.quest__content').length).toBe(1);
    expect(title()).toBe('Soma dos pares');
    expect(el.querySelector('.quest__seal')!.textContent!.trim()).toBe('Fácil');
    expect(el.querySelector('.quest__count')!.textContent).toContain('1 de 3');
    expect(el.querySelector('.quest__description')!.textContent).toContain('Descrição 1');
    expect(el.querySelector('.quest__gold')!.textContent).toContain('+10');
    const start = el.querySelector('.quest__start')!;
    expect(start.textContent!.trim()).toBe('Entrar na quest');
    expect(start.getAttribute('href')).toBe('/batalha/1');
    expect((el.querySelector('.quest') as HTMLElement).style.getPropertyValue('--quest-image')).toContain('bg_quest_3');
  });

  it('passes with the arrows, wrapping around, and jumps with the dots', () => {
    const { fixture, el, title } = render();
    const [prev, next] = Array.from(el.querySelectorAll<HTMLButtonElement>('.quest__arrow'));
    next.click();
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');
    expect(el.querySelector('.quest__seal')!.textContent!.trim()).toBe('Média');
    prev.click();
    prev.click();
    fixture.detectChanges();
    expect(title()).toBe('Labirinto');

    const dots = Array.from(el.querySelectorAll<HTMLButtonElement>('.dot'));
    dots[0].click();
    fixture.detectChanges();
    expect(title()).toBe('Soma dos pares');
    expect(el.querySelector('.dot')!.getAttribute('aria-current')).toBe('true');
  });

  it('passes with a swipe past the threshold, and not with a small one', () => {
    const { fixture, el, title } = render();
    const card = el.querySelector('.quest')!;
    const swipe = (from: number, to: number) => {
      card.dispatchEvent(Object.assign(new Event('pointerdown'), { clientX: from, pointerId: 1 }));
      card.dispatchEvent(Object.assign(new Event('pointerup'), { clientX: to, pointerId: 1 }));
      fixture.detectChanges();
    };
    swipe(300, 280);
    expect(title()).toBe('Soma dos pares');
    swipe(300, 200);
    expect(title()).toBe('O mapa do tesouro');
  });

  it('passes with the keyboard arrows, but not while typing or with a visible pop-up', () => {
    const { fixture, title } = render();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');

    const input = document.createElement('input');
    document.body.appendChild(input);
    input.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true }));
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');
    input.remove();

    const modal = document.createElement('div');
    modal.setAttribute('aria-modal', 'true');
    document.body.appendChild(modal);
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    fixture.detectChanges();
    expect(title()).toBe('O mapa do tesouro');
    modal.remove();
  });

  it('shows "Resolvida" and "Rever" for a solved quest, without arrows when it is the only one', () => {
    const { el } = render([QUESTS[2]]);
    expect(el.querySelector('.card__done')!.textContent).toContain('Resolvida');
    const review = el.querySelector('.card__start--review')!;
    expect(review.textContent!.trim()).toBe('Rever');
    expect(review.getAttribute('href')).toBe('/quests/3/solucoes');
    expect(el.querySelector('.quest__arrow')).toBeNull();
  });

  it('passes by itself every few seconds, but not while the mouse is over it', () => {
    vi.useFakeTimers();
    try {
      const { fixture, el, title } = render();
      vi.advanceTimersByTime(AUTOPLAY_MS);
      fixture.detectChanges();
      expect(title()).toBe('O mapa do tesouro');

      el.dispatchEvent(new MouseEvent('mouseenter'));
      vi.advanceTimersByTime(AUTOPLAY_MS * 2);
      fixture.detectChanges();
      expect(title()).toBe('O mapa do tesouro');

      el.dispatchEvent(new MouseEvent('mouseleave'));
      vi.advanceTimersByTime(AUTOPLAY_MS);
      fixture.detectChanges();
      expect(title()).toBe('Labirinto');
      fixture.destroy();
    } finally {
      vi.useRealTimers();
    }
  });
});
