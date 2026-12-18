import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthApi } from '../../../../../../core/api/auth-api';
import { MasterDto, ProgrammingLanguage, UpdatePlayerRequest } from '../../../../../../core/api/api.models';
import { toApiError } from '../../../../../../core/api/api-error';
import { AuthService } from '../../../../../../services/auth';

const LANGUAGES: { id: ProgrammingLanguage; label: string }[] = [
  { id: 'JavaScript', label: 'JavaScript' },
  { id: 'Python', label: 'Python' },
  { id: 'CSharp', label: 'C#' }
];

@Component({
  selector: 'app-account-panel',
  standalone: true,
  imports: [FormsModule],
  host: { id: 'account-panel' },
  templateUrl: './account-panel.html',
  styleUrl: './account-panel.css'
})
export class AccountPanel implements OnInit {
  private readonly api = inject(AuthApi);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly languages = LANGUAGES;
  readonly player = this.auth.player;
  readonly masters = signal<MasterDto[]>([]);

  readonly displayName = signal('');
  readonly bio = signal('');
  readonly language = signal<ProgrammingLanguage>('JavaScript');
  readonly masterId = signal<number | null>(null);

  readonly saving = signal(false);
  readonly feedback = signal<{ ok: boolean; text: string } | null>(null);

  readonly dirty = computed(() => {
    const p = this.player();
    return !!p && (this.displayName().trim() !== p.displayName || (this.bio().trim() || null) !== (p.bio || null)
      || this.language() !== p.preferredLanguage || this.masterId() !== (p.master?.id ?? null));
  });

  ngOnInit(): void {
    this.api.masters().subscribe({ next: masters => this.masters.set(masters), error: () => undefined });
    const p = this.player();
    if (p) {
      this.reset();
    } else {
      this.auth.refreshPlayer().subscribe({ next: () => this.reset(), error: () => undefined });
    }
  }

  save(): void {
    const p = this.player();
    if (!p || !this.dirty()) {
      return;
    }

    const request: UpdatePlayerRequest = {
      displayName: this.displayName().trim(),
      bio: this.bio().trim(),
      preferredLanguage: this.language()
    };
    const masterId = this.masterId();
    if (masterId !== null) {
      request.masterId = masterId;
    }

    this.saving.set(true);
    this.feedback.set(null);
    this.api.updateMe(request).subscribe({
      next: updated => {
        this.auth.setPlayer(updated);
        this.reset();
        this.saving.set(false);
        this.feedback.set({ ok: true, text: 'Perfil salvo.' });
      },
      error: error => {
        this.saving.set(false);
        this.feedback.set({ ok: false, text: toApiError(error).message });
      }
    });
  }

  logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }

  private reset(): void {
    const p = this.player();
    if (p) {
      this.displayName.set(p.displayName);
      this.bio.set(p.bio ?? '');
      this.language.set(p.preferredLanguage);
      this.masterId.set(p.master?.id ?? null);
    }
  }
}
