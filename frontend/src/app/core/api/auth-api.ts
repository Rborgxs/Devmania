import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { AuthResponse, MasterDto, PlayerMe, RegisterRequest, UpdatePlayerRequest, UserNameAvailability } from './api.models';

@Injectable({ providedIn: 'root' })
export class AuthApi {
  private readonly http = inject(HttpClient);

  sendEmailCode(email: string): Observable<void> {
    return this.http.post<void>(`${API_BASE}/auth/email-code`, { email });
  }

  verifyEmailCode(email: string, code: string): Observable<void> {
    return this.http.post<void>(`${API_BASE}/auth/email-code/verify`, { email, code });
  }

  checkUserName(userName: string): Observable<UserNameAvailability> {
    return this.http.get<UserNameAvailability>(`${API_BASE}/auth/username-available`, {
      params: new HttpParams().set('userName', userName)
    });
  }

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${API_BASE}/auth/register`, request);
  }

  login(login: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${API_BASE}/auth/login`, { login, password });
  }

  masters(): Observable<MasterDto[]> {
    return this.http.get<MasterDto[]>(`${API_BASE}/masters`);
  }

  me(): Observable<PlayerMe> {
    return this.http.get<PlayerMe>(`${API_BASE}/players/me`);
  }

  updateMe(request: UpdatePlayerRequest): Observable<PlayerMe> {
    return this.http.put<PlayerMe>(`${API_BASE}/players/me`, request);
  }

  changePassword(currentPassword: string, newPassword: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${API_BASE}/auth/password`, { currentPassword, newPassword });
  }

  logoutAll(): Observable<void> {
    return this.http.post<void>(`${API_BASE}/auth/logout-all`, null);
  }

  deleteAccount(userName: string): Observable<void> {
    return this.http.delete<void>(`${API_BASE}/players/me`, { body: { userName } });
  }
}
