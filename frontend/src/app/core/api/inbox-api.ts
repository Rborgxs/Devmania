import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { InboxDto } from './social.models';

@Injectable({ providedIn: 'root' })
export class InboxApi {
  private readonly http = inject(HttpClient);

  list(): Observable<InboxDto> {
    return this.http.get<InboxDto>(`${API_BASE}/inbox`);
  }

  markRead(id: string): Observable<InboxDto> {
    return this.http.post<InboxDto>(`${API_BASE}/inbox/${id}/read`, null);
  }

  markAllRead(): Observable<InboxDto> {
    return this.http.post<InboxDto>(`${API_BASE}/inbox/read-all`, null);
  }
}
