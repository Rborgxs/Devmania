import { Component, computed, inject } from '@angular/core';
import { BattleStateService, EditorFile } from '../../../../../../services/battle-state';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

interface TreeNode {
  name: string;
  depth: number;
  folder: boolean;
  file: EditorFile | null;
}

// Árvore dos arquivos da quest: clicar abre o arquivo como aba no editor.
@Component({
  selector: 'app-tab-files',
  standalone: true,
  imports: [PxIcon],
  template: `
    <div class="files">
      <h3 class="files__title">Pasta da quest</h3>
      <ul class="files__tree" role="tree" aria-label="Arquivos da quest">
        @for (node of tree(); track $index) {
          @if (node.folder) {
            <li class="files__folder" role="treeitem" [style.padding-left.px]="node.depth * 16">
              <app-px-icon name="folder" [size]="18" /> {{ node.name }}/
            </li>
          } @else {
            <li role="treeitem" [style.padding-left.px]="node.depth * 16">
              <button class="files__file" type="button" [class.files__file--active]="node.file!.path === battleState.activePath()"
                (click)="battleState.openFile(node.file!.path)"
                [attr.aria-label]="'Abrir ' + node.file!.path + (node.file!.editable ? '' : ' (só leitura)')">
                <app-px-icon [name]="node.file!.editable ? 'file' : 'lock'" [size]="18" />
                <span class="files__name">{{ node.name }}</span>
              </button>
            </li>
          }
        }
      </ul>
      <p class="files__hint">
        @if (battleState.isProject()) {
          Edite os arquivos com o lápis; os com cadeado são do projeto e só podem ser lidos. Os testes chamam a função do seu arquivo.
        } @else {
          Esta quest tem um arquivo: a sua solução.
        }
      </p>
    </div>
  `,
  styles: `
    .files { display: grid; gap: 12px; font-family: var(--font-code); }
    .files__title { margin: 0; font-family: var(--font-ui); font-size: 1.1rem; }
    .files__tree { list-style: none; margin: 0; padding: 0; display: grid; gap: 2px; }
    .files__folder { display: flex; align-items: center; gap: 6px; padding: 4px 0; font-size: 0.9rem; color: #5a4128; }
    .files__file {
      display: flex; align-items: center; gap: 8px; width: 100%; padding: 6px 8px; font-family: var(--font-code);
      font-size: 0.9rem; color: var(--px-parchment-text); background: transparent; border: 2px solid transparent; cursor: pointer; text-align: left;
    }
    .files__file:hover { background: var(--px-parchment-dark); }
    .files__file--active { border-color: var(--px-parchment-inner); background: var(--px-parchment-dark); }
    .files__file:focus-visible { outline: 2px solid var(--px-wood-inner); }
    .files__hint { margin: 0; font-size: 0.8rem; color: #5a4128; }
  `
})
export class TabFiles {
  readonly battleState = inject(BattleStateService);

  // Pastas antes dos arquivos, cada uma com o seu conteúdo embaixo.
  readonly tree = computed<TreeNode[]>(() => {
    const nodes: TreeNode[] = [];
    const seen = new Set<string>();
    const files = [...this.battleState.files()].sort((a, b) => a.path.localeCompare(b.path));
    for (const file of files) {
      const parts = file.path.split('/');
      for (let i = 0; i < parts.length - 1; i++) {
        const folder = parts.slice(0, i + 1).join('/');
        if (!seen.has(folder)) {
          seen.add(folder);
          nodes.push({ name: parts[i], depth: i, folder: true, file: null });
        }
      }
      nodes.push({ name: parts[parts.length - 1], depth: parts.length - 1, folder: false, file });
    }
    return nodes;
  });
}
