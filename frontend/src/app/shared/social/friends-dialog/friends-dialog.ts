import { Component, input, output, viewChild } from '@angular/core';
import { PxDialog } from '../../px-dialog/px-dialog';
import { FriendsPanel } from '../friends-panel/friends-panel';

// Pop-up Amigos da casa: o painel de amigos na variante larga, por cima da casa escurecida.
@Component({
  selector: 'app-friends-dialog',
  standalone: true,
  imports: [PxDialog, FriendsPanel],
  template: `
    <app-px-dialog labelledBy="friends-title" width="min(1320px, 94vw)" (closed)="close()">
      <app-friends-panel variant="wide" [inviteHidden]="inviteHidden()" />
    </app-px-dialog>
  `
})
export class FriendsDialog {
  readonly inviteHidden = input<readonly string[]>([]);
  readonly closed = output<void>();

  private readonly panel = viewChild(FriendsPanel);

  // Com o perfil ou o desafio aberto por cima, o Esc fecha só ele.
  close(): void {
    if (this.panel()?.hasDialog()) return;
    this.closed.emit();
  }
}
