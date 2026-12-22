import { Component, computed, inject, input, output, signal } from '@angular/core';
import { AuthApi } from '../../../../../../core/api/auth-api';
import { toApiError } from '../../../../../../core/api/api-error';
import { PxDialog } from '../../../../../../shared/px-dialog/px-dialog';

// Excluir a conta: só libera com o nome de usuário digitado certinho.
@Component({
  selector: 'app-delete-dialog',
  standalone: true,
  imports: [PxDialog],
  template: `
    <app-px-dialog labelledBy="del-title" width="min(560px, 94vw)" (closed)="closed.emit()">
      <form class="dlg" (submit)="submit($event)">
        <h2 id="del-title" class="dlg__title">Excluir conta</h2>
        <p class="dlg__text">Seu progresso some para sempre: rating, ouro, joias, itens, amigos e guilda. Não dá para desfazer.</p>
        <label class="field">Digite <strong>{{ userName() }}</strong> para confirmar
          <input type="text" autocomplete="off" [value]="typed()" (input)="typed.set($any($event.target).value)" (keydown)="$event.stopPropagation()">
        </label>
        @if (error(); as message) { <p class="error" role="alert">{{ message }}</p> }
        <div class="actions">
          <button type="button" class="px-btn" (click)="closed.emit()">Cancelar</button>
          <button type="submit" class="px-btn danger" [disabled]="!matches() || busy()">{{ busy() ? 'Excluindo…' : 'Excluir para sempre' }}</button>
        </div>
      </form>
    </app-px-dialog>
  `,
  styleUrl: '../settings-dialog.css'
})
export class DeleteDialog {
  readonly userName = input.required<string>();
  readonly closed = output<void>();
  readonly deleted = output<void>();
  private readonly api = inject(AuthApi);

  readonly typed = signal('');
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  readonly matches = computed(() => this.typed().trim().replace(/^@/, '').toLowerCase() === this.userName().toLowerCase());

  submit(event: Event): void {
    event.preventDefault();
    if (!this.matches() || this.busy()) return;
    this.busy.set(true);
    this.error.set(null);
    this.api.deleteAccount(this.userName()).subscribe({
      next: () => this.deleted.emit(),
      error: err => {
        this.error.set(toApiError(err).message);
        this.busy.set(false);
      }
    });
  }
}
