import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { Solucoes } from './solucoes';
import { SolutionsPage } from '../../../core/api/solutions.models';

const page = (overrides: Partial<SolutionsPage> = {}): SolutionsPage => ({
  questId: 7,
  questTitle: 'O pergaminho do tesoureiro',
  total: 1,
  page: 1,
  pageSize: 10,
  items: [{
    id: 's1', userId: 'u1', displayName: 'ByteCavaleiro', avatarUrl: null, language: 'JavaScript', code: 'const x = 1;',
    similar: 312, likes: 42, likedByMe: false, comments: 8, mine: false, createdAt: '2026-12-21T12:00:00Z'
  }],
  mine: null,
  mentor: { name: 'Aldric', imageUrl: null, comment: 'Bom trabalho!' },
  nextQuests: [{ questId: 8, kind: 'Daily', difficulty: 'Medium', dayLevel: null, title: 'Soma dos Pares' }],
  languages: ['JavaScript', 'Python'],
  ...overrides
});

describe('Solucoes', () => {
  function setup() {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [{ provide: ActivatedRoute, useValue: { paramMap: of(convertToParamMap({ questId: '7' })) } }]
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Solucoes);
    fixture.detectChanges();
    // Primeira carga sem linguagem; a segunda já na linguagem da quest.
    http.expectOne(r => r.url === '/api/v1/quests/7/solutions' && !r.params.has('language')).flush(page());
    http.expectOne(r => r.url === '/api/v1/quests/7/solutions' && r.params.get('language') === 'JavaScript').flush(page());
    fixture.detectChanges();
    return { fixture, http };
  }

  it('shows the mentor, the cards with similar count and the next quests', () => {
    const { fixture, http } = setup();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Aldric');
    expect(text).toContain('Bom trabalho!');
    expect(text).toContain('1 solução');
    expect(text).toContain('312 usuários fizeram semelhante');
    expect(text).toContain('Soma dos Pares');
    expect(text).toContain('MÉDIO');
    http.verify();
  });

  it('filters and language reload the list; the active one is pressed', () => {
    const { fixture, http } = setup();
    const filters = fixture.nativeElement.querySelectorAll('.filter') as NodeListOf<HTMLButtonElement>;
    expect(filters[0].getAttribute('aria-pressed')).toBe('true');

    filters[1].click();
    http.expectOne(r => r.params.get('filter') === 'Used' && r.params.get('language') === 'JavaScript').flush(page());
    fixture.detectChanges();
    expect(filters[1].getAttribute('aria-pressed')).toBe('true');

    const python = fixture.nativeElement.querySelector('[aria-label="Linguagem Python"]') as HTMLButtonElement;
    python.click();
    http.expectOne(r => r.params.get('language') === 'Python' && r.params.get('filter') === 'Used').flush(page({ items: [], total: 0 }));
    fixture.detectChanges();
    expect(python.getAttribute('aria-pressed')).toBe('true');
    expect(fixture.nativeElement.textContent).toContain('Nenhuma solução nesta linguagem ainda.');
    http.verify();
  });

  it('collapses the right column to a thin strip and remembers it', () => {
    const { fixture } = setup();
    (fixture.nativeElement.querySelector('[aria-label="Recolher as próximas quests"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.side--right')).toBeNull();
    expect(localStorage.getItem('devmania.solucoes.direita.recolhida')).toBe('1');

    (fixture.nativeElement.querySelector('[aria-label="Mostrar as próximas quests"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.side--right')).not.toBeNull();
  });

  it('opens the comments under the card and posts a new one', () => {
    const { fixture, http } = setup();
    (fixture.nativeElement.querySelector('.card__comments') as HTMLButtonElement).click();
    http.expectOne('/api/v1/solutions/s1/comments').flush([{ id: 1, userId: 'u2', displayName: 'OrcDoBackend', text: 'Bonito!', createdAt: '' }]);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Bonito!');

    fixture.componentInstance.setDraft('s1', 'Boa!');
    fixture.componentInstance.sendComment(fixture.componentInstance.items()[0]);
    http.expectOne(r => r.method === 'POST' && r.url === '/api/v1/solutions/s1/comments')
      .flush({ id: 2, userId: 'me', displayName: 'Eu', text: 'Boa!', createdAt: '' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('9 comentários');
    http.verify();
  });
});
