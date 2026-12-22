import { TestBed } from '@angular/core/testing';
import { Biblioteca } from './biblioteca';
import { BibliotecaProgress, PROGRESS_PREFIX } from './biblioteca-progress';
import { TRAILS } from './biblioteca.data';
import { AuthService } from '../../../../services/auth';
import { PlayerMe } from '../../../../core/api/api.models';

const KEY = `${PROGRESS_PREFIX}u1`;

describe('Biblioteca', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ imports: [Biblioteca] });
    TestBed.inject(AuthService).setPlayer({ userId: 'u1', displayName: 'Byte', master: null, skin: 'cavaleiro-1' } as unknown as PlayerMe);
  });

  it('saves and reads the progress per user in localStorage', () => {
    const progress = TestBed.inject(BibliotecaProgress);
    progress.toggle('front-end-js', 0);
    progress.toggle('front-end-js', 1);
    expect(JSON.parse(localStorage.getItem(KEY)!)).toEqual({ 'front-end-js': [0, 1] });

    progress.toggle('front-end-js', 0);
    expect(progress.done('front-end-js')).toEqual([1]);

    // Outro usuário começa do zero.
    TestBed.inject(AuthService).setPlayer({ userId: 'u2' } as unknown as PlayerMe);
    expect(progress.done('front-end-js')).toEqual([]);
  });

  it('ignores broken data in localStorage', () => {
    localStorage.setItem(KEY, '{not json');
    expect(TestBed.inject(BibliotecaProgress).done('front-end-js')).toEqual([]);
    localStorage.setItem(KEY, JSON.stringify({ 'front-end-js': [1, 'x', 2.5, 3] }));
    // Troca de usuário e volta: a leitura do meio faz o progresso ser relido do navegador.
    TestBed.inject(AuthService).setPlayer({ userId: 'u9' } as unknown as PlayerMe);
    expect(TestBed.inject(BibliotecaProgress).done('front-end-js')).toEqual([]);
    TestBed.inject(AuthService).setPlayer({ userId: 'u1' } as unknown as PlayerMe);
    expect(TestBed.inject(BibliotecaProgress).done('front-end-js')).toEqual([1, 3]);
  });

  it('lists the trails, shows "Continuar" with progress and opens the roadmap with "2/8"', () => {
    localStorage.setItem(KEY, JSON.stringify({ 'front-end-js': [0, 1] }));
    const fixture = TestBed.createComponent(Biblioteca);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelectorAll('.trail').length).toBe(TRAILS.length);
    const front = el.querySelector('.trail')!;
    expect(front.textContent).toContain('Front-end com JavaScript');
    expect(front.textContent).toContain('8 módulos · ~30 h');
    expect(front.querySelector('.trail__go')!.textContent).toContain('Continuar');

    (front.querySelector('.trail__go') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(el.querySelector('.progress__count')!.textContent!.trim()).toBe('2/8');
    const marks = Array.from(el.querySelectorAll('.step__mark')).map(m => m.textContent!.trim());
    expect(marks.slice(0, 4)).toEqual(['✓', '✓', '•', '○']);
    expect(el.querySelector('#module-title')!.textContent).toContain('Git e GitHub');
    expect(el.querySelector('.building__back')!.textContent).toContain('Voltar ao roadmap');

    const external = el.querySelector('a.link[target="_blank"]') as HTMLAnchorElement;
    expect(external.rel).toBe('noopener');
    expect(Array.from(el.querySelectorAll('.tag')).map(t => t.textContent!.trim())).toContain('OFICIAL');

    (el.querySelector('.done-btn') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(el.querySelector('.progress__count')!.textContent!.trim()).toBe('3/8');

    (el.querySelector('.building__back') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(el.querySelector('.trail')).not.toBeNull();
  });
});
