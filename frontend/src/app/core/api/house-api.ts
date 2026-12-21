import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';

@Injectable({ providedIn: 'root' })
export class HouseApi {
  private readonly http = inject(HttpClient);

  // Convite de visita: chega no inbox do amigo.
  invite(friendId: string): Observable<void> {
    return this.http.post<void>(`${API_BASE}/house/invites`, { friendId });
  }
}
