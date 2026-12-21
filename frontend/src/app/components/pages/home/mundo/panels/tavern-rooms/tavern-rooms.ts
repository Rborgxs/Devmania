import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { TavernApi } from '../../../../../../core/api/tavern-api';
import { ChatLine, TavernTheme } from '../../../../../../core/api/world.models';
import { ChatLog } from '../../../../../../shared/chat-log/chat-log';

// Salas por tema da Taberna: escolher a sala e conversar com quem está nela.
@Component({
  selector: 'app-tavern-rooms',
  standalone: true,
  imports: [ChatLog],
  template: `
    <div class="tavern">
      <div class="tavern__themes" role="radiogroup" aria-label="Sala">
        @for (theme of themes(); track theme.id) {
          <button class="tavern__theme" type="button" role="radio" [attr.aria-checked]="theme.id === current()"
            [class.tavern__theme--active]="theme.id === current()" (click)="choose.emit(theme.id)">
            {{ theme.name }} <span class="tavern__count">{{ theme.players }}</span>
          </button>
        }
      </div>
      <app-chat-log [lines]="lines()" [myId]="myId()" (send)="send.emit($event)" />
    </div>
  `,
  styles: `
    .tavern { display: grid; gap: 0.75rem; }
    .tavern__themes { display: flex; flex-wrap: wrap; gap: 0.4rem; }
    .tavern__theme { font-family: var(--fonte-std); padding: 0.4rem 0.7rem; border: 1px solid var(--color-brown-second); background: var(--color-black); color: var(--color-yellow-secundary); cursor: pointer; }
    .tavern__theme--active { border-color: var(--color-yellow-primary); color: var(--color-yellow-primary); }
    .tavern__count { margin-left: 0.3rem; font-size: 0.75rem; color: var(--color-gray); }
  `
})
export class TavernRooms implements OnInit {
  private readonly api = inject(TavernApi);

  readonly current = input.required<string>();
  readonly lines = input.required<ChatLine[]>();
  readonly myId = input<string | null>(null);
  readonly choose = output<string>();
  readonly send = output<string>();

  readonly themes = signal<TavernTheme[]>([]);

  ngOnInit(): void {
    this.api.rooms().subscribe({ next: themes => this.themes.set(themes), error: () => this.themes.set([]) });
  }
}
