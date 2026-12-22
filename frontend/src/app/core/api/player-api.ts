import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { FriendProfileDto, PlayerSettingsDto, LedgerCurrency, LedgerPageDto, PlayerProfileDto, StreakCalendarDto } from './api.models';

// Dados da Home: pop-up do perfil, calendário da ofensiva e histórico do Tesouro.
@Injectable({ providedIn: 'root' })
export class PlayerApi {
  private readonly http = inject(HttpClient);

  profile(): Observable<PlayerProfileDto> {
    return this.http.get<PlayerProfileDto>(`${API_BASE}/players/me/profile`);
  }

  friendProfile(userId: string): Observable<FriendProfileDto> {
    return this.http.get<FriendProfileDto>(`${API_BASE}/players/${userId}/profile`);
  }

  streak(year?: number, month?: number): Observable<StreakCalendarDto> {
    let params = new HttpParams();
    if (year !== undefined) params = params.set('year', year);
    if (month !== undefined) params = params.set('month', month);
    return this.http.get<StreakCalendarDto>(`${API_BASE}/players/me/streak`, { params });
  }

  ledger(currency: LedgerCurrency | null, page = 1, pageSize = 7): Observable<LedgerPageDto> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (currency) params = params.set('currency', currency);
    return this.http.get<LedgerPageDto>(`${API_BASE}/players/me/ledger`, { params });
  }

  settings(): Observable<PlayerSettingsDto> {
    return this.http.get<PlayerSettingsDto>(`${API_BASE}/players/me/settings`);
  }

  updateSettings(change: Partial<PlayerSettingsDto>): Observable<PlayerSettingsDto> {
    return this.http.put<PlayerSettingsDto>(`${API_BASE}/players/me/settings`, change);
  }
}
