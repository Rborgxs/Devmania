import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { FriendDuelChallengeDto, FriendDuelStartedDto, FriendsDto } from './social.models';
import { GameMode } from './duel.models';
import { PlayerLookupDto } from './api.models';

@Injectable({ providedIn: 'root' })
export class FriendsApi {
  private readonly http = inject(HttpClient);

  list(): Observable<FriendsDto> {
    return this.http.get<FriendsDto>(`${API_BASE}/friends`);
  }

  // Perfil público de um jogador pelo @nome, antes de convidar.
  lookup(userName: string): Observable<PlayerLookupDto> {
    return this.http.get<PlayerLookupDto>(`${API_BASE}/players/lookup`, { params: new HttpParams().set('userName', userName) });
  }

  invite(userName: string): Observable<FriendsDto> {
    return this.http.post<FriendsDto>(`${API_BASE}/friends`, { userName });
  }

  accept(friendshipId: string): Observable<FriendsDto> {
    return this.http.post<FriendsDto>(`${API_BASE}/friends/${friendshipId}/accept`, null);
  }

  decline(friendshipId: string): Observable<FriendsDto> {
    return this.http.post<FriendsDto>(`${API_BASE}/friends/${friendshipId}/decline`, null);
  }

  remove(friendshipId: string): Observable<FriendsDto> {
    return this.http.delete<FriendsDto>(`${API_BASE}/friends/${friendshipId}`);
  }

  challenge(friendUserId: string, mode: GameMode): Observable<FriendDuelChallengeDto> {
    return this.http.post<FriendDuelChallengeDto>(`${API_BASE}/friends/${friendUserId}/duels`, { mode });
  }

  acceptDuel(challengeId: string): Observable<FriendDuelStartedDto> {
    return this.http.post<FriendDuelStartedDto>(`${API_BASE}/friends/duels/${challengeId}/accept`, null);
  }

  declineDuel(challengeId: string): Observable<void> {
    return this.http.post<void>(`${API_BASE}/friends/duels/${challengeId}/decline`, null);
  }
}
