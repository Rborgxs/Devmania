import { Injectable, signal, computed, inject } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { AuthApi } from '../core/api/auth-api';
import { AuthResponse } from '../core/api/api.models';
import { AuthService } from './auth';

export type SignupStep =
  | 'welcome'
  | 'verification'
  | 'password'
  | 'master'
  | 'confirmation';

export interface SignupData {
  authProvider: 'google' | 'github' | null;
  email: string;
  verificationCode: string;
  password: string;
  /** Id numérico do mestre na API (GET /api/v1/masters). */
  masterId: number | null;
  name: string;
  username: string;
}

const STEP_ORDER: SignupStep[] = [
  'welcome', 'verification', 'password', 'master', 'confirmation'
];

const EMPTY_DATA: SignupData = {
  authProvider: null,
  email: '',
  verificationCode: '',
  password: '',
  masterId: null,
  name: '',
  username: ''
};

/**
 * Fluxo do cadastro: pedir código por e-mail → conferir o código → senha → mestre → nome e
 * usuário → registrar. A conta só é criada no fim, quando a API consome o código.
 */
@Injectable({ providedIn: 'root' })
export class SignupService {
  private readonly api = inject(AuthApi);
  private readonly auth = inject(AuthService);

  private readonly currentStepSignal = signal<SignupStep>('welcome');
  private readonly dataSignal = signal<SignupData>({ ...EMPTY_DATA });

  readonly currentStep = this.currentStepSignal.asReadonly();
  readonly data = this.dataSignal.asReadonly();

  readonly currentStepIndex = computed(() =>
    STEP_ORDER.indexOf(this.currentStepSignal())
  );

  readonly totalSteps = computed(() => STEP_ORDER.length);

  readonly progressPercent = computed(() =>
    Math.round(((this.currentStepIndex() + 1) / this.totalSteps()) * 100)
  );

  readonly canGoBack = computed(() => this.currentStepIndex() > 0);

  updateData(partial: Partial<SignupData>): void {
    this.dataSignal.update(current => ({ ...current, ...partial }));
  }

  goToNextStep(): void {
    const nextIndex = this.currentStepIndex() + 1;
    if (nextIndex < STEP_ORDER.length) {
      this.currentStepSignal.set(STEP_ORDER[nextIndex]);
    }
  }

  goToPreviousStep(): void {
    const prevIndex = this.currentStepIndex() - 1;
    if (prevIndex >= 0) {
      this.currentStepSignal.set(STEP_ORDER[prevIndex]);
    }
  }

  /** Pede o código de verificação e, se a API aceitar, segue para a etapa do código. */
  requestCode(email: string): Observable<void> {
    return this.api.sendEmailCode(email).pipe(
      tap(() => {
        this.updateData({ email, authProvider: null });
        this.currentStepSignal.set('verification');
      })
    );
  }

  /** Reenvia o código para o e-mail já informado. */
  resendCode(): Observable<void> {
    return this.api.sendEmailCode(this.dataSignal().email);
  }

  /** Confere o código sem consumi-lo; a conta só é criada no fim do fluxo. */
  verifyCode(code: string): Observable<void> {
    return this.api.verifyEmailCode(this.dataSignal().email, code).pipe(
      tap(() => {
        this.updateData({ verificationCode: code });
        this.goToNextStep();
      })
    );
  }

  /** Cria a conta e já deixa o jogador logado. */
  register(): Observable<AuthResponse> {
    const data = this.dataSignal();
    return this.auth.register({
      email: data.email,
      code: data.verificationCode,
      password: data.password,
      userName: data.username,
      displayName: data.name,
      masterId: data.masterId
    });
  }

  reset(): void {
    this.currentStepSignal.set('welcome');
    this.dataSignal.set({ ...EMPTY_DATA });
  }
}
