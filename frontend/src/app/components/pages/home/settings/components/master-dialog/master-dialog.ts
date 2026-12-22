import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { AuthApi } from '../../../../../../core/api/auth-api';
import { MasterDto } from '../../../../../../core/api/api.models';
import { toApiError } from '../../../../../../core/api/api-error';
import { PxDialog } from '../../../../../../shared/px-dialog/px-dialog';
import { masterProfileSrc } from '../../../duel/duel-format';

// Escolher outro mestre (a mesma lista do cadastro, GET /masters).
@Component({
  selector: 'app-master-dialog',
  standalone: true,
  imports: [PxDialog],
  template: `
    <app-px-dialog labelledBy="master-title" width="min(900px, 94vw)" (closed)="closed.emit()">
      <div class="dlg">
        <h2 id="master-title" class="dlg__title">Escolha seu mestre</h2>
        <p class="dlg__text">O mestre aparece nos balcões do mapa e assina os conselhos.</p>
        @if (error(); as message) { <p class="error" role="alert">{{ message }}</p> }
        <div class="masters" role="radiogroup" aria-labelledby="master-title">
          @for (m of masters(); track m.id) {
            <button type="button" role="radio" class="master" [class.master--on]="m.id === current()" [attr.aria-checked]="m.id === current()"
              (click)="choose.emit(m.id)">
              <img class="master__img" [src]="image(m.imageUrl)" alt="">
              <span class="master__name">{{ m.name }}</span>
              <span class="master__title">{{ m.title }}</span>
            </button>
          }
        </div>
      </div>
    </app-px-dialog>
  `,
  styleUrl: '../settings-dialog.css',
  styles: `
    .masters { display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); gap: 12px; }
    .master { display: grid; justify-items: center; gap: 4px; padding: 12px 8px; color: var(--px-text); background: var(--px-wood-dark); border: 4px solid var(--px-wood-border); cursor: pointer; }
    .master--on { border-color: var(--px-gold); box-shadow: inset 0 0 0 2px var(--px-gold); }
    .master:focus-visible { outline: 3px solid var(--px-gold-light); outline-offset: 2px; }
    .master__img { width: 96px; height: 96px; object-fit: contain; image-rendering: pixelated; }
    .master__name { font-family: var(--font-ui); font-size: 1.15rem; color: var(--px-parchment); }
    .master__title { font-family: var(--font-ui); font-size: 0.85rem; color: var(--px-muted); text-align: center; }
  `
})
export class MasterDialog implements OnInit {
  readonly current = input<number | null>(null);
  readonly closed = output<void>();
  readonly choose = output<number>();
  private readonly api = inject(AuthApi);

  readonly masters = signal<MasterDto[]>([]);
  readonly error = signal<string | null>(null);
  readonly image = masterProfileSrc;

  ngOnInit(): void {
    this.api.masters().subscribe({ next: m => this.masters.set(m), error: err => this.error.set(toApiError(err).message) });
  }
}
