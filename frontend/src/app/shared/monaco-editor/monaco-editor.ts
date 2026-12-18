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
import { MONACO_LOADER } from './monaco-token';

/**
 * Editor Monaco de JavaScript (duelos são sempre em JavaScript). Copiar e colar ficam bloqueados.
 *
 * O texto só é trocado de fora quando {@link version} muda (problema novo ou volta de uma queda);
 * cada tecla sai por {@link valueChange}, sem recarregar o editor (assim o cursor não pula).
 */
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
  /** Linguagem do editor: JavaScript nos duelos de código, HTML no Style. */
  readonly language = input<'javascript' | 'html'>('javascript');

  readonly valueChange = output<string>();
  readonly blocked = output<BlockedAction>();

  readonly ready = signal(false);
  readonly failed = signal(false);

  private readonly container = viewChild.required<ElementRef<HTMLDivElement>>('container');
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly destroyRef = inject(DestroyRef);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly loadMonaco = inject(MONACO_LOADER);

  private instance: editor.IStandaloneCodeEditor | null = null;
  private monaco: Awaited<ReturnType<typeof this.loadMonaco>> | null = null;
  private applyingExternal = false;

  constructor() {
    if (this.isBrowser) {
      const unguard = guardClipboard(this.host.nativeElement, action => this.blocked.emit(action));
      this.destroyRef.onDestroy(unguard);
      afterNextRender(() => void this.create());
    }

    effect(() => {
      this.version();
      const value = untracked(() => this.value());
      untracked(() => this.setText(value));
    });

    effect(() => {
      this.instance?.updateOptions({ readOnly: this.readOnly() });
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
        theme: 'vs-dark',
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
      for (const keys of [
        KeyMod.CtrlCmd | KeyCode.KeyC,
        KeyMod.CtrlCmd | KeyCode.KeyX,
        KeyMod.CtrlCmd | KeyCode.KeyV,
        KeyMod.Shift | KeyCode.Insert,
        KeyMod.CtrlCmd | KeyCode.Insert
      ]) {
        instance.addCommand(keys, noop);
      }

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
