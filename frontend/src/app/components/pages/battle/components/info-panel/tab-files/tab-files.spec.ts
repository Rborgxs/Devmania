import { TestBed } from '@angular/core/testing';
import { TabFiles } from './tab-files';
import { BattleStateService } from '../../../../../../services/battle-state';
import { QuestDetail } from '../../../../../../core/api/api.models';

describe('TabFiles', () => {
  it('lists folders and files; clicking opens the file as a tab', () => {
    const state = TestBed.inject(BattleStateService);
    state.quest.set({
      id: 9, kind: 'Weekly', starters: [{ language: 'JavaScript', functionName: 'f', starterCode: '' }],
      files: [
        { path: 'src/vogais.js', content: 'a', editable: true },
        { path: 'src/texto.js', content: 'b', editable: false }
      ]
    } as unknown as QuestDetail);
    state.openFile('src/vogais.js');

    const fixture = TestBed.createComponent(TabFiles);
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('src/');
    expect(text).toContain('vogais.js');

    const readOnly = fixture.nativeElement.querySelector('[aria-label="Abrir src/texto.js (só leitura)"]') as HTMLButtonElement;
    readOnly.click();
    expect(state.openTabs()).toEqual(['src/vogais.js', 'src/texto.js']);
    expect(state.activePath()).toBe('src/texto.js');
  });
});
