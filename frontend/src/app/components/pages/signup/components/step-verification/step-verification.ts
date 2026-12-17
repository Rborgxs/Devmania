import {
  Component,
  signal,
  computed,
  inject,
  ElementRef,
  ViewChildren,
  QueryList,
  AfterViewInit,
  OnDestroy
} from '@angular/core';
import { SignupService } from '../../../../../services/signup';
import { toApiError } from '../../../../../core/api/api-error';
import { KingDialogueLayout } from '../../../../layout/king-dialogue/king-dialogue';

/** A API gera códigos de 6 dígitos, válidos por 15 minutos. */
const CODE_LENGTH = 6;

/** A API só aceita um novo pedido de código depois de 60 segundos. */
const RESEND_COOLDOWN_SECONDS = 60;

@Component({
  selector: 'app-step-verification',
  standalone: true,
  imports: [KingDialogueLayout],
  templateUrl: './step-verification.html',
  styleUrl: './step-verification.css'
})
export class StepVerification implements AfterViewInit, OnDestroy {
  @ViewChildren('digitInput') digitInputs!: QueryList<ElementRef<HTMLInputElement>>;

  private readonly signupService = inject(SignupService);

  readonly digits = signal<string[]>(Array(CODE_LENGTH).fill(''));
  readonly resendCountdown = signal(RESEND_COOLDOWN_SECONDS);
  readonly checking = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  readonly code = computed(() => this.digits().join(''));
  readonly isComplete = computed(() => this.code().length === CODE_LENGTH);
  readonly canResend = computed(() => this.resendCountdown() === 0);
  readonly email = computed(() => this.signupService.data().email);

  private resendTimer?: ReturnType<typeof setInterval>;

  ngAfterViewInit(): void {
    this.startResendCountdown();
    this.digitInputs.first?.nativeElement.focus();
  }

  ngOnDestroy(): void {
    clearInterval(this.resendTimer);
  }

  onInput(event: Event, index: number): void {
    const input = event.target as HTMLInputElement;
    const value = input.value.replace(/\D/g, '').slice(-1);

    const updated = [...this.digits()];
    updated[index] = value;
    this.digits.set(updated);
    this.error.set(null);

    if (value && index < CODE_LENGTH - 1) {
      this.digitInputs.get(index + 1)?.nativeElement.focus();
    }
  }

  onKeydown(event: KeyboardEvent, index: number): void {
    if (event.key === 'Backspace' && !this.digits()[index] && index > 0) {
      this.digitInputs.get(index - 1)?.nativeElement.focus();
    }
  }

  onPaste(event: ClipboardEvent): void {
    event.preventDefault();
    const pasted = event.clipboardData?.getData('text').replace(/\D/g, '').slice(0, CODE_LENGTH) ?? '';
    if (!pasted) {
      return;
    }

    const updated = Array(CODE_LENGTH).fill('');
    for (let i = 0; i < pasted.length; i++) {
      updated[i] = pasted[i];
    }
    this.digits.set(updated);

    const lastFilledIndex = Math.min(pasted.length, CODE_LENGTH) - 1;
    this.digitInputs.get(lastFilledIndex)?.nativeElement.focus();
  }

  continue(): void {
    if (!this.isComplete() || this.checking()) {
      return;
    }

    this.checking.set(true);
    this.error.set(null);
    this.signupService.verifyCode(this.code()).subscribe({
      next: () => this.checking.set(false),
      error: err => {
        this.checking.set(false);
        this.error.set(toApiError(err).message);
      }
    });
  }

  resendCode(): void {
    if (!this.canResend()) {
      return;
    }

    this.error.set(null);
    this.signupService.resendCode().subscribe({
      next: () => {
        this.digits.set(Array(CODE_LENGTH).fill(''));
        this.notice.set('Enviamos um novo código. O anterior deixou de valer.');
        this.startResendCountdown();
      },
      error: err => this.error.set(toApiError(err).message)
    });
  }

  private startResendCountdown(): void {
    this.resendCountdown.set(RESEND_COOLDOWN_SECONDS);
    clearInterval(this.resendTimer);

    this.resendTimer = setInterval(() => {
      const current = this.resendCountdown();
      if (current <= 1) {
        clearInterval(this.resendTimer);
        this.resendCountdown.set(0);
      } else {
        this.resendCountdown.set(current - 1);
      }
    }, 1000);
  }
}
