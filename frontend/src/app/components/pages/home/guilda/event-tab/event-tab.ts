import { Component, computed, input } from '@angular/core';
import { GUILD_RULES, GuildDetail } from '../../../../../core/api/guild.models';
import { SheetPreview } from '../../../../../shared/sheet-preview/sheet-preview';

// Aba Evento: o chefe da semana (vida = 300 × membros) e o desafio do clã (5 × membros), com o top 5 de dano.
@Component({
  selector: 'app-guild-event-tab',
  standalone: true,
  imports: [SheetPreview],
  templateUrl: './event-tab.html',
  styleUrl: './event-tab.css'
})
export class GuildEventTab {
  readonly guild = input.required<GuildDetail>();
  readonly rules = GUILD_RULES;

  readonly members = computed(() => Math.max(1, this.guild().members.length));
  readonly boss = computed(() => {
    const e = this.guild().event;
    if (!e) return null;
    const left = Math.max(0, e.hp - e.damage);
    return { event: e, left, percent: Math.round((left / Math.max(1, e.hp)) * 100) };
  });
  readonly challenge = computed(() => {
    const c = this.guild().challenge;
    return { ...c, percent: Math.min(100, Math.round((c.done / Math.max(1, c.goal)) * 100)), done: Math.min(c.done, c.goal) };
  });
  readonly guaranteed = computed(() => !!this.guild().event?.defeated || this.guild().challenge.done >= this.guild().challenge.goal);
}
