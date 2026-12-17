import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { GlobalRankingDto, MyLeagueDto } from './league.models';

/** Ligas da semana: o grupo do jogador e o ranking global do Cristal. */
@Injectable({ providedIn: 'root' })
export class LeagueApi {
  private readonly http = inject(HttpClient);

  myGroup(): Observable<MyLeagueDto> {
    return this.http.get<MyLeagueDto>(`${API_BASE}/leagues/me/group`);
  }

  global(): Observable<GlobalRankingDto> {
    return this.http.get<GlobalRankingDto>(`${API_BASE}/leagues/global`);
  }
}
