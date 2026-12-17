import { Component, signal, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../services/auth';
import { toApiError } from '../../../core/api/api-error';
import { PrivacyTermsModal } from '../../shared/privacy-terms-modal/privacy-terms-modal';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [RouterLink, FormsModule, PrivacyTermsModal],
  host: { id: 'login' },
  templateUrl: './login.html',
  styleUrl: './login.css'
})
export class Login {
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);

  username = signal('');
  password = signal('');
  showPassword = signal(false);
  lgpdAccepted = signal(false);
  privacyModalOpen = signal(false);
  submitting = signal(false);
  error = signal<string | null>(null);
  socialNotice = signal<string | null>(null);

  togglePassword(): void {
    this.showPassword.update(v => !v);
  }

  openPrivacyModal(event: Event): void {
    event.preventDefault();
    this.privacyModalOpen.set(true);
  }

  closePrivacyModal(): void {
    this.privacyModalOpen.set(false);
  }

  onSubmit(): void {
    if (!this.lgpdAccepted() || this.submitting()) {
      return;
    }

    const login = this.username().trim();
    if (!login || !this.password()) {
      this.error.set('Informe o usuário (ou e-mail) e a senha.');
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.authService.login(login, this.password()).subscribe({
      next: () => {
        this.submitting.set(false);
        this.router.navigateByUrl('/masmorra');
      },
      error: err => {
        this.submitting.set(false);
        this.error.set(toApiError(err).message);
      }
    });
  }

  loginWithGithub(): void {
    this.socialNotice.set('O login com GitHub chega em breve. Por enquanto, entre com usuário e senha.');
  }

  loginWithGoogle(): void {
    this.socialNotice.set('O login com Google chega em breve. Por enquanto, entre com usuário e senha.');
  }
}
