import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import {
  ProgrammingLanguage,
  QuestDetail,
  RunResponse,
  StartQuestResponse,
  SubmitResponse,
  TerminalCommandResponse,
  TodayResponse,
  UnlockHintResponse
} from './api.models';

/** Prática: quests do dia, Rodar/Debug, Verificar, dicas e CMD (seção 12: Prática). */
@Injectable({ providedIn: 'root' })
export class PracticeApi {
  private readonly http = inject(HttpClient);

  today(): Observable<TodayResponse> {
    return this.http.get<TodayResponse>(`${API_BASE}/quests/today`);
  }

  quest(id: number): Observable<QuestDetail> {
    return this.http.get<QuestDetail>(`${API_BASE}/quests/${id}`);
  }

  start(id: number): Observable<StartQuestResponse> {
    return this.http.post<StartQuestResponse>(`${API_BASE}/quests/${id}/start`, {});
  }

  run(id: number, code: string, language: ProgrammingLanguage): Observable<RunResponse> {
    return this.http.post<RunResponse>(`${API_BASE}/quests/${id}/run`, { code, language });
  }

  submit(id: number, code: string, language: ProgrammingLanguage): Observable<SubmitResponse> {
    return this.http.post<SubmitResponse>(`${API_BASE}/quests/${id}/submit`, { code, language });
  }

  unlockHint(id: number, order: number): Observable<UnlockHintResponse> {
    return this.http.post<UnlockHintResponse>(`${API_BASE}/quests/${id}/hints/${order}`, {});
  }

  terminal(command: string): Observable<TerminalCommandResponse> {
    return this.http.post<TerminalCommandResponse>(`${API_BASE}/terminal/commands`, { command });
  }
}
