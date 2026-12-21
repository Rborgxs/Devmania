import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { ChatLine, TavernTheme } from './world.models';

@Injectable({ providedIn: 'root' })
export class TavernApi {
  private readonly http = inject(HttpClient);

  rooms(): Observable<TavernTheme[]> {
    return this.http.get<TavernTheme[]>(`${API_BASE}/tavern/rooms`);
  }

  chat(theme: string): Observable<ChatLine[]> {
    return this.http.get<ChatLine[]>(`${API_BASE}/tavern/rooms/${theme}/chat`);
  }
}
