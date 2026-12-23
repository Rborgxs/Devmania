import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { RunResponse } from './api.models';
import { AcademyOverview, PlayerStats, StartTrainingRequest, TrainingSession, TrainingSubmitResponse } from './academy.models';

@Injectable({ providedIn: 'root' })
export class AcademyApi {
  private readonly http = inject(HttpClient);

  overview(): Observable<AcademyOverview> {
    return this.http.get<AcademyOverview>(`${API_BASE}/academy/topics`);
  }

  start(request: StartTrainingRequest): Observable<TrainingSession> {
    return this.http.post<TrainingSession>(`${API_BASE}/academy/sessions`, request);
  }

  session(id: string): Observable<TrainingSession> {
    return this.http.get<TrainingSession>(`${API_BASE}/academy/sessions/${id}`);
  }

  run(id: string, order: number, code: string): Observable<RunResponse> {
    return this.http.post<RunResponse>(`${API_BASE}/academy/sessions/${id}/items/${order}/run`, { code, language: 'JavaScript' });
  }

  submit(id: string, order: number, code: string): Observable<TrainingSubmitResponse> {
    return this.http.post<TrainingSubmitResponse>(`${API_BASE}/academy/sessions/${id}/items/${order}/submit`, { code, language: 'JavaScript' });
  }

  // Sair no meio: o treino não conta (some do histórico e do desempenho); o ouro não volta.
  abandon(id: string): Observable<void> {
    return this.http.post<void>(`${API_BASE}/academy/sessions/${id}/abandon`, {});
  }

  stats(): Observable<PlayerStats> {
    return this.http.get<PlayerStats>(`${API_BASE}/stats/me`);
  }
}
