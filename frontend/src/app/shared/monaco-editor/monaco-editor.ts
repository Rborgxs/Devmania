import {
  Component,
  DestroyRef,
  ElementRef,
  PLATFORM_ID,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
  viewChild
} from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import type { editor } from 'monaco-editor';
import { BlockedAction, guardClipboard } from '../clipboard-guard';
import { PreferencesService } from '../../services/preferences';
import { MONACO_LOADER } from './monaco-token';

export type MonacoLanguage = 'javascript' | 'html' | 'python' | 'csharp';

@Component({
  selector: 'app-monaco-editor',
  standalone: true,
  host: { class: 'monaco-editor-host' },
  template: `
    <div #container class="monaco-editor-host__container" [class.monaco-editor-host__container--hidden]="!ready()"></div>
    @if (!ready()) {
      <p class="monaco-editor-host__loading">{{ failed() ? 'Não foi possível carregar o editor. Recarregue a página.' : 'Carregando o editor…' }}</p>
    }
  `,
  styles: `
    :host { display: block; position: relative; height: 100%; min-height: 16rem; }
    .monaco-editor-host__container { position: absolute; inset: 0; }
    .monaco-editor-host__container--hidden { visibility: hidden; }
    .monaco-editor-host__loading {
      position: absolute; inset: 0; display: grid; place-items: center;
      color: var(--color-gray); font-family: var(--fonte-std);
    }
  `
})
export class MonacoEditor {
  readonly value = input('');
  readonly version = input(0);
  readonly readOnly = input(false);
  readonly ariaLabel = input('Editor de código');
  readonly language = input<MonacoLanguage>('javascript');
  // Na Prática copiar e colar é livre; no duelo, bloqueado.
  readonly allowClipboard = input(false);

  readonly valueChange = output<string>();
  // Linha e coluna do cursor, para a barra de status.
  readonly cursorChange = output<{ line: number; column: number }>();
  readonly blocked = output<BlockedAction>();

  readonly ready = signal(false);
  readonly failed = signal(false);

  private readonly container = viewChild.required<ElementRef<HTMLDivElement>>('container');
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly loadMonaco = inject(MONACO_LOADER);
  private readonly prefs = inject(PreferencesService);

  private instance: editor.IStandaloneCodeEditor | null = null;
  private monaco: Awaited<ReturnType<typeof this.loadMonaco>> | null = null;
  private applyingExternal = false;

  constructor() {
    if (this.isBrowser) {
      afterNextRender(() => {
        if (!this.allowClipboard()) {
          this.destroyRef.onDestroy(guardClipboard(this.host.nativeElement, action => this.blocked.emit(action)));
        }
        void this.create();
      });
    }

    effect(() => {
      this.version();
      const value = untracked(() => this.value());
      untracked(() => this.setText(value));
    });

    effect(() => {
      this.instance?.updateOptions({ readOnly: this.readOnly() });
    });

    // Tema do editor escolhido nas Configurações.
    effect(() => {
      const theme = this.prefs.monacoTheme();
      if (this.instance && this.monaco) this.monaco.editor.setTheme(theme);
    });

    effect(() => {
      const language = this.language();
      const model = this.instance?.getModel();
      if (model && this.monaco) {
        this.monaco.editor.setModelLanguage(model, language);
      }
    });
  }

  focus(): void {
    this.instance?.focus();
  }

  private async create(): Promise<void> {
    try {
      const monaco = await this.loadMonaco();
      this.monaco = monaco;
      const instance = monaco.editor.create(this.container().nativeElement, {
        value: this.value(),
        language: this.language(),
        theme: this.prefs.monacoTheme(),
        automaticLayout: true,
        minimap: { enabled: false },
        fontSize: 14,
        tabSize: 2,
        scrollBeyondLastLine: false,
        contextmenu: false,
        dragAndDrop: false,
        dropIntoEditor: { enabled: false },
        pasteAs: { enabled: false },
        copyWithSyntaxHighlighting: false,
        readOnly: this.readOnly(),
        ariaLabel: this.ariaLabel()
      });

      // Reforço do bloqueio: os atalhos de copiar, recortar e colar não fazem nada no editor.
      const noop = () => this.blocked.emit('paste');
      const { KeyMod, KeyCode } = monaco;
      for (const keys of this.allowClipboard() ? [] : [
        KeyMod.CtrlCmd | KeyCode.KeyC,
        KeyMod.CtrlCmd | KeyCode.KeyX,
        KeyMod.CtrlCmd | KeyCode.KeyV,
        KeyMod.Shift | KeyCode.Insert,
        KeyMod.CtrlCmd | KeyCode.Insert
      ]) {
        instance.addCommand(keys, noop);
      }

      instance.onDidChangeCursorPosition(event =>
        this.cursorChange.emit({ line: event.position.lineNumber, column: event.position.column }));

      instance.onDidChangeModelContent(() => {
        if (!this.applyingExternal) {
          this.valueChange.emit(instance.getValue());
        }
      });

      this.instance = instance;
      this.destroyRef.onDestroy(() => {
        instance.getModel()?.dispose();
        instance.dispose();
        this.instance = null;
      });
      this.ready.set(true);
    } catch {
      this.failed.set(true);
    }
  }

  private setText(value: string): void {
    const instance = this.instance;
    if (!instance || instance.getValue() === value) {
      return;
    }
    this.applyingExternal = true;
    instance.setValue(value);
    this.applyingExternal = false;
  }
}
