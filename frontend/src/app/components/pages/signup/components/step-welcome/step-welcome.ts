import { Component, signal, computed, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { SignupService } from '../../../../../services/signup';
import { toApiError } from '../../../../../core/api/api-error';
import { KingDialogueLayout } from '../../../../layout/king-dialogue/king-dialogue';

const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

@Component({
  selector: 'app-step-welcome',
  standalone: true,
  imports: [FormsModule, KingDialogueLayout],
  templateUrl: './step-welcome.html',
  styleUrl: './step-welcome.css'
})
export class StepWelcome {
  private readonly signupService = inject(SignupService);

  readonly email = signal('');
  readonly touched = signal(false);
  readonly sending = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  readonly isEmailValid = computed(() => EMAIL_REGEX.test(this.email().trim()));
  readonly showEmailError = computed(() => this.touched() && !this.isEmailValid() && this.email().length > 0);

  continueWith(provider: 'google' | 'github'): void {
    const name = provider === 'google' ? 'Google' : 'GitHub';
    this.notice.set(`O cadastro com ${name} chega em breve. Por enquanto, continue com o seu e-mail.`);
  }

  onEmailBlur(): void {
    this.touched.set(true);
  }

  continueWithEmail(): void {
    if (!this.isEmailValid()) {
      this.touched.set(true);
      return;
    }

    this.sending.set(true);
    this.error.set(null);
    this.signupService.requestCode(this.email().trim()).subscribe({
      next: () => this.sending.set(false),
      error: err => {
        this.sending.set(false);
        this.error.set(toApiError(err).message);
      }
    });
  }
}
