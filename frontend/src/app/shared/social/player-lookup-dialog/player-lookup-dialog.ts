import { Component, computed, inject, input, output, signal } from '@angular/core';
import { PlayerLookupDto } from '../../../core/api/api.models';
import { SocialService } from '../../../services/social';
import { PxDialog } from '../../px-dialog/px-dialog';
import { PxIcon } from '../../px-icon/px-icon';
import { SheetPreview } from '../../sheet-preview/sheet-preview';
import { leagueLabel } from '../../league-label';

// Resultado da busca por @nome: o perfil do jogador e, conforme a relação, "Adicionar amigo", "Aceitar convite"
// ou o aviso de que já são amigos. O convite só sai pelo botão.
@Component({
  selector: 'app-player-lookup-dialog',
  standalone: true,
  imports: [PxDialog, PxIcon, SheetPreview],
  templateUrl: './player-lookup-dialog.html',
  styleUrl: './player-lookup-dialog.css'
})
export class PlayerLookupDialog {
  readonly result = input.required<PlayerLookupDto>();
  readonly closed = output<void>();

  readonly social = inject(SocialService);
  readonly sent = signal(false);
  readonly accepted = signal(false);

  readonly profile = computed(() => this.result().profile);
  readonly league = computed(() => leagueLabel(this.profile().league.league, this.profile().league.division));
  readonly relation = computed(() => (this.sent() ? 'Outgoing' : this.accepted() ? 'Friend' : this.result().relation));

  add(): void {
    this.social.invite(this.result().userName, () => this.sent.set(true));
  }

  accept(): void {
    const id = this.result().friendshipId;
    if (!id) return;
    this.social.accept(id);
    this.accepted.set(true);
  }
}
