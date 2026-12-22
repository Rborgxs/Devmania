import { Component, computed, input } from '@angular/core';
import { EMBLEM_COLORS } from '../../../../../core/api/guild.models';
import { PxIcon } from '../../../../../shared/px-icon/px-icon';

// Emblema da guilda: o ícone escolhido num círculo da cor escolhida, com aro dourado.
@Component({
  selector: 'app-guild-emblem',
  standalone: true,
  imports: [PxIcon],
  template: `
    <span class="emblem" [style.--emblem]="background()" [style.width.px]="size()" [style.height.px]="size()"
      role="img" [attr.aria-label]="'Emblema da guilda ' + tag()">
      <app-px-icon [name]="icon()" [size]="iconSize()" />
    </span>
  `,
  styles: `
    :host { display: inline-flex; flex: none; }
    .emblem {
      display: grid; place-items: center; border-radius: 50%;
      background: var(--emblem);
      border: 4px solid var(--px-wood-border);
      box-shadow: inset 0 0 0 4px var(--px-gold), inset 0 0 0 8px rgba(0, 0, 0, 0.25), 0 4px 0 var(--px-shadow);
      color: var(--px-parchment);
    }
  `
})
export class GuildEmblem {
  readonly icon = input('shield');
  readonly color = input('azul');
  readonly tag = input('');
  readonly size = input(120);

  readonly background = computed(() => EMBLEM_COLORS[this.color()] ?? EMBLEM_COLORS['azul']);
  readonly iconSize = computed(() => Math.round(this.size() * 0.42));
}
