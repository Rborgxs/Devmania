import { TestBed } from '@angular/core/testing';
import { Biblioteca } from './biblioteca';
import { BibliotecaProgress, PROGRESS_PREFIX, moduleKeys } from './biblioteca-progress';
import { TRAILS, linkKey, linkUrl, moduleLinks, thumbnailUrl } from './biblioteca.data';
import { roadmapPath, roadmapPoints } from './biblioteca-roadmap';
import { AuthService } from '../../../../services/auth';
import { PlayerMe } from '../../../../core/api/api.models';

const KEY = `${PROGRESS_PREFIX}u1`;
const FRONT = 'front-end-js';

describe('Biblioteca', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ imports: [Biblioteca] });
    TestBed.inject(AuthService).setPlayer({ userId: 'u1', displayName: 'Byte', master: null, skin: 'cavaleiro-1' } as unknown as PlayerMe);
  });

  it('has real videos and described pages in every module', () => {
    for (const trail of TRAILS) {
      trail.modules.forEach(m => {
        expect(m.videos.some(l => l.kind === 'video')).toBe(true);
        for (const link of moduleLinks(m)) {
          if (link.kind === 'video') {
            expect(link.id).toMatch(/^[\w-]{11}$/);
            expect(link.channel).not.toBe('');
          } else {
            expect(link.description).not.toBe('');
            expect(link.url).not.toContain('youtube.com/results');
          }
        }
      });
    }
    const first = TRAILS[0].modules[0].videos[0];
    expect(first.kind === 'video' && thumbnailUrl(first)).toBe('https://img.youtube.com/vi/8mei6uVttho/hqdefault.jpg');
  });

  it('saves the seen items per user and completes a module when all of them are seen', () => {
    const progress = TestBed.inject(BibliotecaProgress);
    const keys = moduleKeys(FRONT, 0);
    expect(keys.length).toBeGreaterThan(1);

    keys.slice(0, -1).forEach(k => progress.markSeen(FRONT, k));
    expect(progress.moduleDone(FRONT, 0)).toBe(false);
    progress.markSeen(FRONT, keys.at(-1)!);
    expect(progress.moduleDone(FRONT, 0)).toBe(true);
    expect(progress.doneCount(FRONT)).toBe(1);
    expect(JSON.parse(localStorage.getItem(KEY)!)[FRONT]).toEqual(keys);

    progress.toggle(FRONT, keys[0]);
    expect(progress.moduleDone(FRONT, 0)).toBe(false);

    // Outro usuário começa do zero.
    TestBed.inject(AuthService).setPlayer({ userId: 'u2' } as unknown as PlayerMe);
    expect(progress.doneCount(FRONT)).toBe(0);
  });

  it('migrates the old format (module indexes) and ignores broken data', () => {
    localStorage.setItem(KEY, '{not json');
    expect(TestBed.inject(BibliotecaProgress).doneCount(FRONT)).toBe(0);
    localStorage.setItem(KEY, JSON.stringify({ [FRONT]: [1, 'x', 2.5, 3] }));
    // Troca de usuário e volta: o progresso é relido do navegador.
    const progress = TestBed.inject(BibliotecaProgress);
    TestBed.inject(AuthService).setPlayer({ userId: 'u9' } as unknown as PlayerMe);
    expect(progress.doneCount(FRONT)).toBe(0);
    TestBed.inject(AuthService).setPlayer({ userId: 'u1' } as unknown as PlayerMe);
    expect([0, 1, 2, 3].map(i => progress.moduleDone(FRONT, i))).toEqual([false, true, false, true]);
    expect(progress.seen(FRONT, 'x')).toBe(true);
  });

  it('places the roadmap points inside the viewBox, winding from top to bottom', () => {
    for (const n of [1, 5, 9]) {
      const points = roadmapPoints(n);
      expect(points.length).toBe(n);
      points.forEach(p => {
        expect(p.x).toBeGreaterThan(0);
        expect(p.x).toBeLessThan(100);
        expect(p.y).toBeGreaterThan(0);
        expect(p.y).toBeLessThan(100);
      });
      for (let i = 1; i < n; i++) {
        expect(points[i].y).toBeGreaterThan(points[i - 1].y);
        expect(points[i].x).not.toBe(points[i - 1].x);
      }
    }
    expect(roadmapPath(roadmapPoints(3)).match(/C /g)!.length).toBe(2);
    expect(roadmapPoints(0)).toEqual([]);
  });

  it('opens the roadmap, marks items when opened and completes the module automatically', () => {
    const progress = TestBed.inject(BibliotecaProgress);
    [0, 1].forEach(i => moduleKeys(FRONT, i).forEach(k => progress.markSeen(FRONT, k)));
    const fixture = TestBed.createComponent(Biblioteca);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelectorAll('.trail').length).toBe(TRAILS.length);
    const front = el.querySelector('.trail')!;
    expect(front.textContent).toContain('8 módulos · ~30 h');
    expect(front.querySelector('.trail__go')!.textContent).toContain('Continuar');
    (front.querySelector('.trail__go') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(el.querySelector('.progress__count')!.textContent!.trim()).toBe('2/8');
    expect(el.querySelector('.roadmap__svg path')!.getAttribute('d')).toMatch(/^M /);
    const statuses = () => Array.from(el.querySelectorAll('.milestone')).map(m => m.getAttribute('data-status'));
    expect(statuses().slice(0, 4)).toEqual(['done', 'done', 'current', 'todo']);
    expect(el.querySelectorAll('.milestone')[2].querySelector('app-sheet-preview')).not.toBeNull();
    expect(el.querySelector('#module-title')!.textContent).toContain('Git e GitHub');
    expect(el.querySelector('.building__back')!.textContent).toContain('Voltar ao roadmap');

    // Cards: vídeo com miniatura e página com descrição; o externo abre em nova aba.
    const module = TRAILS[0].modules[2];
    const links = moduleLinks(module);
    const cards = () => Array.from(el.querySelectorAll<HTMLElement>('.card'));
    expect(cards().length).toBe(links.length);
    expect(el.querySelector<HTMLImageElement>('.card[data-kind="video"] .card__thumb')!.src)
      .toContain('img.youtube.com/vi/');
    expect(el.querySelector('.card[data-kind="page"] .card__desc')!.textContent).not.toBe('');
    expect(el.querySelector('.page--right .kicker')!.textContent).toContain(`0 de ${links.length} vistos`);

    // Clicar no link marca; a caixinha desmarca.
    const external = cards().map(c => c.querySelector<HTMLAnchorElement>('a.card__link[target="_blank"]')).find(Boolean)!;
    expect(external.rel).toBe('noopener');
    external.addEventListener('click', e => e.preventDefault());
    external.click();
    fixture.detectChanges();
    const firstKey = linkKey(2, links.find(l => linkUrl(l) === external.getAttribute('href'))!);
    expect(progress.seen(FRONT, firstKey)).toBe(true);
    expect(el.querySelector('.page--right .kicker')!.textContent).toContain(`1 de ${links.length} vistos`);

    const box = el.querySelector<HTMLInputElement>('.card--seen input[type="checkbox"]')!;
    box.click();
    fixture.detectChanges();
    expect(progress.seen(FRONT, firstKey)).toBe(false);

    // Todos marcados: o módulo conclui, o marco acende e a barra sobe.
    cards().forEach(c => c.querySelector<HTMLInputElement>('input[type="checkbox"]')!.click());
    fixture.detectChanges();
    expect(statuses()[2]).toBe('done');
    expect(statuses()[3]).toBe('current');
    expect(el.querySelector('.progress__count')!.textContent!.trim()).toBe('3/8');
    expect(el.querySelector('.page--right .kicker')!.textContent).toContain('concluído');

    // Clicar num marco abre o módulo.
    (el.querySelectorAll<HTMLButtonElement>('.milestone__btn')[5]).click();
    fixture.detectChanges();
    expect(el.querySelector('#module-title')!.textContent).toContain(TRAILS[0].modules[5].title);

    (el.querySelector('.building__back') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(el.querySelector('.trail')).not.toBeNull();
  });
});
