import { Component, computed, inject, output, signal } from '@angular/core';
import { AuthApi } from '../../../../../../core/api/auth-api';
import { toApiError } from '../../../../../../core/api/api-error';
import { AuthService } from '../../../../../../services/auth';
import { PxDialog } from '../../../../../../shared/px-dialog/px-dialog';

// Trocar a senha: atual, nova e confirmação. As outras sessões caem; esta continua com o token novo.
@Component({
  selector: 'app-password-dialog',
  standalone: true,
  imports: [PxDialog],
  template: `
    <app-px-dialog labelledBy="pw-title" width="min(520px, 94vw)" (closed)="closed.emit()">
      <form class="dlg" (submit)="submit($event)">
        <h2 id="pw-title" class="dlg__title">Trocar senha</h2>
        <p class="dlg__text">Pelo menos 8 caracteres, com uma letra minúscula e um número. Os outros dispositivos saem da conta.</p>
        <label class="field">Senha atual
          <input type="password" autocomplete="current-password" [value]="current()" (input)="current.set($any($event.target).value)">
        </label>
        <label class="field">Nova senha
          <input type="password" autocomplete="new-password" [value]="next()" (input)="next.set($any($event.target).value)">
        </label>
        <label class="field">Confirmar a nova senha
          <input type="password" autocomplete="new-password" [value]="confirm()" (input)="confirm.set($any($event.target).value)">
        </label>
        @if (mismatch()) { <p class="error" role="alert">As senhas novas não são iguais.</p> }
        @if (error(); as message) { <p class="error" role="alert">{{ message }}</p> }
        @if (done()) { <p class="ok" role="status">Senha trocada.</p> }
        <div class="actions">
          <button type="button" class="px-btn" (click)="closed.emit()">{{ done() ? 'Fechar' : 'Cancelar' }}</button>
          <button type="submit" class="px-btn px-btn--green" [disabled]="!canSubmit()">{{ busy() ? 'Trocando…' : 'Trocar senha' }}</button>
        </div>
      </form>
    </app-px-dialog>
  `,
  styleUrl: '../settings-dialog.css'
})
export class PasswordDialog {
  readonly closed = output<void>();
  private readonly api = inject(AuthApi);
  private readonly auth = inject(AuthService);

  readonly current = signal('');
  readonly next = signal('');
  readonly confirm = signal('');
  readonly busy = signal(false);
  readonly done = signal(false);
  readonly error = signal<string | null>(null);

  readonly mismatch = computed(() => this.confirm().length > 0 && this.confirm() !== this.next());
  readonly canSubmit = computed(() => !this.busy() && !this.done() && !!this.current() && this.next().length >= 8 && this.next() === this.confirm());

  submit(event: Event): void {
    event.preventDefault();
    if (!this.canSubmit()) return;
    this.busy.set(true);
    this.error.set(null);
    this.api.changePassword(this.current(), this.next()).subscribe({
      next: response => {
        this.auth.replaceSession(response);
        this.busy.set(false);
        this.done.set(true);
      },
      error: err => {
        const e = toApiError(err);
        this.error.set(e.fieldErrors?.['newPassword']?.[0] ?? e.message);
        this.busy.set(false);
      }
    });
  }
}
