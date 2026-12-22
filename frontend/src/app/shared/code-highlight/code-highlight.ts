import { Component, PLATFORM_ID, effect, inject, input, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { MONACO_LOADER } from '../monaco-editor/monaco-token';
import { ProgrammingLanguage } from '../../core/api/api.models';

const MONACO_ID: Record<ProgrammingLanguage, string> = { JavaScript: 'javascript', Python: 'python', CSharp: 'csharp' };

// Código só de leitura com destaque de sintaxe (monaco.editor.colorize). No servidor e até carregar: texto puro.
@Component({
  selector: 'app-code-highlight',
  standalone: true,
  template: `
    @if (html(); as markup) {
      <pre class="code" [class.code--bare]="bare()" [innerHTML]="markup"></pre>
    } @else {
      <pre class="code" [class.code--bare]="bare()">{{ code() }}</pre>
    }
  `,
  styles: `
    :host { display: block; }
    .code {
      margin: 0; padding: 12px 14px; overflow-x: auto; max-height: 360px;
      font-family: var(--font-code); font-size: 0.82rem; line-height: 1.55;
      color: #d4d4d4; background: var(--px-editor); border: 3px solid var(--px-wood-border);
    }
    .code--bare { border: none; padding: 16px 24px; font-size: 0.9rem; max-height: 420px; }
  `
})
export class CodeHighlight {
  readonly code = input.required<string>();
  readonly language = input<ProgrammingLanguage>('JavaScript');
  // Sem moldura, colado nas bordas do cartão.
  readonly bare = input(false);
  readonly html = signal<string | null>(null);

  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly loadMonaco = inject(MONACO_LOADER);

  constructor() {
    effect(() => {
      const code = this.code();
      const language = MONACO_ID[this.language()];
      this.html.set(null);
      if (!this.isBrowser) return;
      void this.loadMonaco().then(async monaco => {
        monaco.editor.setTheme('vs-dark');
        const markup = await monaco.editor.colorize(code, language, { tabSize: 2 });
        if (code === this.code()) this.html.set(markup);
      }).catch(() => undefined);
    });
  }
}
