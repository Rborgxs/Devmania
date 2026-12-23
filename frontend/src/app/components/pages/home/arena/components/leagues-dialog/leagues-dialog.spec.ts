import { TestBed } from '@angular/core/testing';
import { LeaguesDialog } from './leagues-dialog';
import { LEAGUE_COLOR } from '../../arena';

describe('LeaguesDialog', () => {
  it('lists the 7 leagues in order, what each unlocks, and highlights where the player is', () => {
    TestBed.configureTestingModule({ imports: [LeaguesDialog] });
    const fixture = TestBed.createComponent(LeaguesDialog);
    fixture.componentRef.setInput('current', 'Safira');
    fixture.componentRef.setInput('division', 2);
    fixture.componentRef.setInput('colors', LEAGUE_COLOR);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    const names = Array.from(el.querySelectorAll('.league__name')).map(n => n.textContent!.trim());
    expect(names).toEqual(['Madeira', 'Pedra', 'Safira', 'Rubi', 'Ametista', 'Diamante', 'Cristal']);
    const here = el.querySelector('.league--here')!;
    expect(here.querySelector('.league__name')!.textContent).toBe('Safira');
    expect(here.querySelector('.league__here')!.textContent).toContain('Você está aqui · Safira II');
    expect(here.textContent).toContain('Libera: Modo Fix');
    expect(el.querySelectorAll('.league')[3].textContent).toContain('Libera: Modo Style');
    expect(el.querySelectorAll('.league')[6].textContent).toContain('Ranking global dos 100 melhores');
  });
});
