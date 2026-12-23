import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DuelProblemPanel } from './duel-problem-panel';
import { DuelSession } from '../../../../../../services/duel-session';
import { duelState } from '../../../../../../testing/duel-state';

describe('DuelProblemPanel', () => {
  let component: DuelProblemPanel;
  let fixture: ComponentFixture<DuelProblemPanel>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DuelProblemPanel],
      providers: [DuelSession],
    }).compileComponents();

    fixture = TestBed.createComponent(DuelProblemPanel);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('in Style shows only the reference image, without context, and opens it in full screen', () => {
    const session = fixture.debugElement.injector.get(DuelSession);
    session.applyState(duelState({
      mode: 'Style',
      style: { templateId: 7, title: 'Card de perfil', description: 'Monte o card.', difficulty: 'Easy', width: 400, height: 300, imageUrl: '/api/v1/style/7.png' }
    } as never));
    // O efeito que baixa a imagem zera a referência quando o Style muda: a imagem "chega" depois.
    fixture.detectChanges();
    component.referenceUrl.set('blob:referencia');
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('.reference__img')!.getAttribute('src')).toBe('blob:referencia');
    expect(el.querySelector('.sheet__title')).toBeNull();
    expect(el.textContent).not.toContain('Monte o card.');
    expect(el.textContent).not.toContain('Referência');

    (el.querySelector('.reference__full') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(document.querySelector('app-px-dialog .reference__full-img')!.getAttribute('src')).toBe('blob:referencia');
  });
});
