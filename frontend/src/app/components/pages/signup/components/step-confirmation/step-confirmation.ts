import { Component, signal, computed, inject, effect, OnDestroy } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { SignupService } from '../../../../../services/signup';
import { AuthApi } from '../../../../../core/api/auth-api';
import { toApiError } from '../../../../../core/api/api-error';

type ConfirmationPhase = 'form' | 'transition';
type UsernameStatus = 'idle' | 'checking' | 'available' | 'taken';

const REDIRECT_DELAY_MS = 2500;
const CHECK_DELAY_MS = 500;

@Component({
  selector: 'app-step-confirmation',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './step-confirmation.html',
  styleUrl: './step-confirmation.css'
})
export class StepConfirmation implements OnDestroy {
  private readonly signupService = inject(SignupService);
  private readonly router = inject(Router);
  private readonly api = inject(AuthApi);

  private checkTimeout?: ReturnType<typeof setTimeout>;
  private checkSubscription?: Subscription;

  readonly phase = signal<ConfirmationPhase>('form');

  readonly name = signal(this.signupService.data().name);
  readonly username = signal(this.signupService.data().username);
  readonly usernameStatus = signal<UsernameStatus>('idle');
  readonly usernameMessage = signal<string | null>(null);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  constructor() {
    // Consulta a API (com atraso) enquanto o jogador digita o nome de usuário.
    effect(() => {
      const value = this.username().trim();
      clearTimeout(this.checkTimeout);
      this.checkSubscription?.unsubscribe();

      if (value.length === 0) {
        this.usernameStatus.set('idle');
        this.usernameMessage.set(null);
        return;
      }

      this.usernameStatus.set('checking');
      this.checkTimeout = setTimeout(() => {
        this.checkSubscription = this.api.checkUserName(value).subscribe({
          next: result => {
            this.usernameStatus.set(result.available ? 'available' : 'taken');
            this.usernameMessage.set(result.message);
          },
          error: err => {
            this.usernameStatus.set('idle');
            this.usernameMessage.set(toApiError(err).message);
          }
        });
      }, CHECK_DELAY_MS);
    });
  }

  readonly canFinish = computed(() =>
    this.name().trim().length > 0 &&
    this.username().trim().length > 0 &&
    this.usernameStatus() === 'available' &&
    !this.submitting()
  );

  onUsernameInput(value: string): void {
    const sanitized = value.replace(/\s/g, '').toLowerCase();
    this.username.set(sanitized);
  }

  finishSignup(): void {
    if (!this.canFinish()) {
      return;
    }

    this.signupService.updateData({
      name: this.name().trim(),
      username: this.username().trim()
    });

    this.submitting.set(true);
    this.error.set(null);
    this.signupService.register().subscribe({
      next: () => {
        this.phase.set('transition');
        // O reset volta o fluxo para a primeira etapa: só depois de sair da tela de cadastro.
        setTimeout(() => this.router.navigateByUrl('/masmorra').then(() => this.signupService.reset()), REDIRECT_DELAY_MS);
      },
      error: err => {
        this.submitting.set(false);
        this.error.set(toApiError(err).message);
      }
    });
  }

  ngOnDestroy(): void {
    clearTimeout(this.checkTimeout);
    this.checkSubscription?.unsubscribe();
  }
}
