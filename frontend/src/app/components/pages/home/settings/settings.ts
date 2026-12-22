import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { NgTemplateOutlet } from '@angular/common';
import { map } from 'rxjs';
import { AuthApi } from '../../../../core/api/auth-api';
import { PlayerApi } from '../../../../core/api/player-api';
import { PlayerSettingsDto, ProgrammingLanguage, UpdatePlayerRequest } from '../../../../core/api/api.models';
import { toApiError } from '../../../../core/api/api-error';
import { AuthService } from '../../../../services/auth';
import { EditorTheme, Preferences, PreferencesService } from '../../../../services/preferences';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { masterProfileSrc } from '../duel/duel-format';
import { PasswordDialog } from './components/password-dialog/password-dialog';
import { MasterDialog } from './components/master-dialog/master-dialog';
import { DeleteDialog } from './components/delete-dialog/delete-dialog';

export type SettingsSection = 'conta' | 'jogo' | 'som' | 'notificacoes' | 'acessibilidade' | 'sessao';

export const SECTIONS: { id: SettingsSection; label: string }[] = [
  { id: 'conta', label: 'Conta' },
  { id: 'jogo', label: 'Jogo' },
  { id: 'som', label: 'Som e tela' },
  { id: 'notificacoes', label: 'Notificações' },
  { id: 'acessibilidade', label: 'Acessibilidade' },
  { id: 'sessao', label: 'Sessão' }
];

export const TEXT_DEBOUNCE_MS = 500;

export type RowState = { state: 'saving' | 'saved' | 'error'; text?: string };

const LANGUAGES: { id: ProgrammingLanguage; label: string }[] = [
  { id: 'JavaScript', label: 'JS' },
  { id: 'Python', label: 'PY' },
  { id: 'CSharp', label: 'C#' }
];

const NOTIFICATIONS: { key: keyof PlayerSettingsDto; label: string; hint: string }[] = [
  { key: 'mentorTips', label: 'Conselhos do mestre', hint: 'Lembretes quando você passa dias sem praticar' },
  { key: 'invites', label: 'Convites e desafios', hint: 'Amizade, visita à casa e guilda (os convites continuam em Amigos e na Guilda)' },
  { key: 'events', label: 'Eventos e torneios', hint: 'Torneio cancelado e prêmios' },
  { key: 'petCare', label: 'Pet com fome', hint: 'Quando um pet fica triste' }
];

// Configurações: menu de seções (guardado em ?secao=) e linhas que salvam sozinhas.
@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [RouterLink, NgTemplateOutlet, PxIcon, PasswordDialog, MasterDialog, DeleteDialog],
  host: { id: 'settings' },
  templateUrl: './settings.html',
  styleUrl: './settings.css'
})
export class Settings implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly authApi = inject(AuthApi);
  private readonly playerApi = inject(PlayerApi);
  private readonly router = inject(Router);
  readonly prefs = inject(PreferencesService);
  private readonly timers = new Map<string, ReturnType<typeof setTimeout>>();

  readonly sections = SECTIONS;
  readonly languages = LANGUAGES;
  readonly notifications = NOTIFICATIONS;
  readonly player = this.auth.player;

  readonly section = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(map(q => {
      const id = q.get('secao') as SettingsSection | null;
      return SECTIONS.some(s => s.id === id) ? id! : 'conta';
    })),
    { initialValue: 'conta' as SettingsSection }
  );
  readonly sectionLabel = computed(() => SECTIONS.find(s => s.id === this.section())!.label);

  readonly rows = signal<Record<string, RowState>>({});
  readonly displayName = signal('');
  readonly bio = signal('');
  readonly notify = signal<PlayerSettingsDto | null>(null);
  readonly dialog = signal<'password' | 'master' | 'delete' | null>(null);
  readonly sessionError = signal<string | null>(null);

  readonly masterImage = computed(() => masterProfileSrc(this.player()?.master?.imageUrl));
  readonly since = computed(() => {
    const d = this.auth.sessionStartedAt();
    return d ? `${String(d.getDate()).padStart(2, '0')}/${String(d.getMonth() + 1).padStart(2, '0')}` : '—';
  });

  constructor() {
    inject(DestroyRef).onDestroy(() => this.timers.forEach(t => clearTimeout(t)));
  }

  ngOnInit(): void {
    const fill = () => {
      const p = this.player();
      if (!p) return;
      this.displayName.set(p.displayName);
      this.bio.set(p.bio ?? '');
    };
    if (this.player()) fill();
    else this.auth.refreshPlayer().subscribe({ next: fill, error: () => undefined });
    this.playerApi.settings().subscribe({
      next: s => this.notify.set(s),
      error: err => this.mark('notify', { state: 'error', text: toApiError(err).message })
    });
  }

  // ---------- Salvamento automático ----------

  mark(row: string, state: RowState | null): void {
    this.rows.update(r => {
      const next = { ...r };
      if (state) next[row] = state;
      else delete next[row];
      return next;
    });
  }

  // Texto: espera parar de digitar por ~500 ms antes de mandar.
  typeText(row: 'displayName' | 'bio', value: string): void {
    (row === 'displayName' ? this.displayName : this.bio).set(value);
    clearTimeout(this.timers.get(row));
    this.timers.set(row, setTimeout(() => {
      const p = this.player();
      const trimmed = value.trim();
      if (row === 'displayName' && (!trimmed || trimmed === p?.displayName)) return;
      if (row === 'bio' && trimmed === (p?.bio ?? '')) return;
      this.savePlayer(row, row === 'displayName' ? { displayName: trimmed } : { bio: trimmed });
    }, TEXT_DEBOUNCE_MS));
  }

  savePlayer(row: string, change: UpdatePlayerRequest): void {
    this.mark(row, { state: 'saving' });
    this.authApi.updateMe(change).subscribe({
      next: player => {
        this.auth.setPlayer(player);
        this.mark(row, { state: 'saved' });
      },
      error: err => this.mark(row, { state: 'error', text: toApiError(err).message })
    });
  }

  chooseMaster(id: number): void {
    this.dialog.set(null);
    if (id !== this.player()?.master?.id) this.savePlayer('master', { masterId: id });
  }

  setNotify(key: keyof PlayerSettingsDto, value: boolean): void {
    const current = this.notify();
    if (!current) return;
    this.notify.set({ ...current, [key]: value });
    this.mark(key, { state: 'saving' });
    this.playerApi.updateSettings({ [key]: value }).subscribe({
      next: s => {
        this.notify.set(s);
        this.mark(key, { state: 'saved' });
      },
      error: err => {
        this.notify.set(current);
        this.mark(key, { state: 'error', text: toApiError(err).message });
      }
    });
  }

  setPref<K extends keyof Preferences>(key: K, value: Preferences[K]): void {
    this.prefs.set(key, value);
    this.mark(key, { state: 'saved' });
  }

  editorTheme(value: string): void {
    this.setPref('editorTheme', value as EditorTheme);
  }

  // ---------- Sessão ----------

  logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }

  logoutAll(): void {
    this.sessionError.set(null);
    this.authApi.logoutAll().subscribe({
      next: () => this.logout(),
      error: err => this.sessionError.set(toApiError(err).message)
    });
  }

  onDeleted(): void {
    this.dialog.set(null);
    this.auth.logout();
    void this.router.navigateByUrl('/');
  }
}
