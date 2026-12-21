import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { MentorChatAnswer, MentorQuestion, MentorToday } from './mentor.models';

@Injectable({ providedIn: 'root' })
export class MentorApi {
  private readonly http = inject(HttpClient);

  today(): Observable<MentorToday> {
    return this.http.get<MentorToday>(`${API_BASE}/mentor/today`);
  }

  ask(question: MentorQuestion, ref: { questId?: number; trainingProblemId?: number } = {}): Observable<MentorChatAnswer> {
    return this.http.post<MentorChatAnswer>(`${API_BASE}/mentor/chat`, { question, ...ref });
  }
}
