import { Component, OnInit, computed, effect, inject, input, output, signal } from '@angular/core';
import { TavernApi } from '../../../../../../core/api/tavern-api';
import { FriendsApi } from '../../../../../../core/api/friends-api';
import { FriendDto } from '../../../../../../core/api/social.models';
import { TavernTheme } from '../../../../../../core/api/world.models';
import { PxIcon } from '../../../../../../shared/px-icon/px-icon';

// Visual das 4 mesas (fixo no front; o servidor só manda id, nome e jogadores).
export const TAVERN_LOOK: Record<string, { icon: string; color: string; ink: string; summary: string }> = {
  javascript: { icon: 'JS', color: '#e0b84a', ink: '#2b1d12', summary: 'Dúvidas, truques e o caos do this.' },
  'html-css': { icon: '</>', color: '#e8743a', ink: '#fff3ec', summary: 'Layouts, flexbox e aquela div que não centraliza.' },
  carreira: { icon: '$', color: '#4f9f45', ink: '#f4ffe8', summary: 'Vagas, entrevistas, portfólio e primeiro emprego.' },
  papo: { icon: 'mug', color: '#8a5a2b', ink: '#f3d27a', summary: 'Conversa livre: jogos, memes e o resto.' }
};

export const TAVERN_FRIEND_PREFIX = 'Na Taberna';

// Coluna esquerda da Taberna: as mesas (trocar de sala) e os amigos que estão por lá.
@Component({
  selector: 'app-tavern-rooms',
  standalone: true,
  imports: [PxIcon],
  templateUrl: './tavern-rooms.html',
  styleUrl: './tavern-rooms.css'
})
export class TavernRooms implements OnInit {
  private readonly api = inject(TavernApi);
  private readonly friendsApi = inject(FriendsApi);

  readonly current = input.required<string>();
  // Muda a cada troca de mesa ou entrada/saída: recarrega a contagem das salas.
  readonly refresh = input(0);
  readonly choose = output<string>();
  readonly leave = output<void>();

  readonly themes = signal<TavernTheme[]>([]);
  readonly friends = signal<FriendDto[]>([]);
  readonly look = TAVERN_LOOK;

  readonly currentName = computed(() => this.themes().find(t => t.id === this.current())?.name ?? '');
  readonly friendsHere = computed(() => this.friends().filter(f => f.where?.startsWith(TAVERN_FRIEND_PREFIX)));

  constructor() {
    effect(() => {
      this.refresh();
      this.loadRooms();
    });
  }

  ngOnInit(): void {
    this.friendsApi.list().subscribe({ next: data => this.friends.set(data.friends), error: () => this.friends.set([]) });
  }

  private loadRooms(): void {
    this.api.rooms().subscribe({ next: themes => this.themes.set(themes), error: () => undefined });
  }

  friendPlace(friend: FriendDto): string {
    const room = friend.where?.split('·')[1]?.trim() ?? '';
    return room && room === this.currentName() ? 'aqui' : room ? `em ${room}` : '';
  }
}
