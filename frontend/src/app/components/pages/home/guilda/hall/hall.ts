import { Component, computed, input, output } from '@angular/core';
import { GuildMember } from '../../../../../core/api/guild.models';
import { SheetPreview } from '../../../../../shared/sheet-preview/sheet-preview';

// Vagas do salão (em % da sala), longe da mesa do centro e do altar do topo; o primeiro online fica na primeira.
const SLOTS: [number, number][] = [
  [27, 38], [80, 35], [22, 72], [77, 66], [48, 82], [85, 90], [12, 52], [60, 22],
  [38, 26], [90, 52], [10, 88], [35, 92], [65, 92], [52, 62], [18, 22], [70, 50],
  [28, 56], [88, 18], [45, 44], [62, 78]
];

// Salão da guilda: os membros online de frente, com o nome embaixo. Clicar abre o perfil.
@Component({
  selector: 'app-guild-hall',
  standalone: true,
  imports: [SheetPreview],
  templateUrl: './hall.html',
  styleUrl: './hall.css'
})
export class GuildHall {
  readonly members = input.required<GuildMember[]>();
  readonly select = output<GuildMember>();

  readonly online = computed(() => this.members().filter(m => m.presence === 'Online' || m.presence === 'InDuel'));
  readonly placed = computed(() => this.online().slice(0, SLOTS.length).map((member, i) => ({ member, x: SLOTS[i][0], y: SLOTS[i][1] })));
}
