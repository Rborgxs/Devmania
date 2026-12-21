import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { TournamentBoard, TournamentReady } from './tournament.models';

@Injectable({ providedIn: 'root' })
export class TournamentApi {
  private readonly http = inject(HttpClient);

  board(): Observable<TournamentBoard> {
    return this.http.get<TournamentBoard>(`${API_BASE}/tournaments`);
  }

  register(tournamentId: string): Observable<TournamentBoard> {
    return this.http.post<TournamentBoard>(`${API_BASE}/tournaments/${tournamentId}/entry`, {});
  }

  unregister(tournamentId: string): Observable<TournamentBoard> {
    return this.http.delete<TournamentBoard>(`${API_BASE}/tournaments/${tournamentId}/entry`);
  }

  ready(tournamentMatchId: string): Observable<TournamentReady> {
    return this.http.post<TournamentReady>(`${API_BASE}/tournaments/matches/${tournamentMatchId}/ready`, {});
  }
}
