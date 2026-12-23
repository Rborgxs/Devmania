import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { GameMode } from './duel.models';
import { GuildAvailability, GuildDuelChallenge, GuildDuelStarted, GuildInvite, GuildRole, GuildSummary, MyGuild } from './guild.models';
import { ChatLine } from './world.models';

@Injectable({ providedIn: 'root' })
export class GuildApi {
  private readonly http = inject(HttpClient);
  private readonly base = `${API_BASE}/guilds`;

  mine(): Observable<MyGuild> {
    return this.http.get<MyGuild>(`${this.base}/mine`);
  }

  search(q: string): Observable<GuildSummary[]> {
    return this.http.get<GuildSummary[]>(this.base, { params: q ? { q } : {} });
  }

  create(name: string, tag: string, description: string, emblemIcon: string, emblemColor: string): Observable<MyGuild> {
    return this.http.post<MyGuild>(this.base, { name, tag, description, emblemIcon, emblemColor });
  }

  invites(): Observable<GuildInvite[]> {
    return this.http.get<GuildInvite[]>(`${this.base}/invites`);
  }

  availability(name: string, tag: string): Observable<GuildAvailability> {
    return this.http.get<GuildAvailability>(`${this.base}/availability`, { params: { name, tag } });
  }

  invite(userName: string): Observable<void> {
    return this.http.post<void>(`${this.base}/invites`, { userName });
  }

  // Entra direto numa guilda com vaga, sem convite.
  join(id: string): Observable<MyGuild> {
    return this.http.post<MyGuild>(`${this.base}/${id}/join`, {});
  }

  acceptInvite(id: string): Observable<MyGuild> {
    return this.http.post<MyGuild>(`${this.base}/invites/${id}/accept`, {});
  }

  declineInvite(id: string): Observable<MyGuild> {
    return this.http.post<MyGuild>(`${this.base}/invites/${id}/decline`, {});
  }

  leave(): Observable<void> {
    return this.http.post<void>(`${this.base}/leave`, {});
  }

  kick(userId: string): Observable<MyGuild> {
    return this.http.delete<MyGuild>(`${this.base}/members/${userId}`);
  }

  setRole(userId: string, role: GuildRole): Observable<MyGuild> {
    return this.http.put<MyGuild>(`${this.base}/members/${userId}/role`, { role });
  }

  chat(): Observable<ChatLine[]> {
    return this.http.get<ChatLine[]>(`${this.base}/chat`);
  }

  challenge(opponentId: string, mode: GameMode): Observable<GuildDuelChallenge> {
    return this.http.post<GuildDuelChallenge>(`${this.base}/duels`, { opponentId, mode });
  }

  acceptDuel(id: string): Observable<GuildDuelStarted> {
    return this.http.post<GuildDuelStarted>(`${this.base}/duels/${id}/accept`, {});
  }

  declineDuel(id: string): Observable<void> {
    return this.http.post<void>(`${this.base}/duels/${id}/decline`, {});
  }
}
