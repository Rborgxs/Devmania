import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { ProgrammingLanguage } from './api.models';
import { SolutionComment, SolutionFilter, SolutionLikeResponse, SolutionsPage } from './solutions.models';

@Injectable({ providedIn: 'root' })
export class SolutionsApi {
  private readonly http = inject(HttpClient);

  list(questId: number, filter: SolutionFilter, language: ProgrammingLanguage | null, page = 1, pageSize = 10): Observable<SolutionsPage> {
    let params = new HttpParams().set('filter', filter).set('page', page).set('pageSize', pageSize);
    if (language) params = params.set('language', language);
    return this.http.get<SolutionsPage>(`${API_BASE}/quests/${questId}/solutions`, { params });
  }

  like(solutionId: string): Observable<SolutionLikeResponse> {
    return this.http.post<SolutionLikeResponse>(`${API_BASE}/solutions/${solutionId}/like`, {});
  }

  comments(solutionId: string): Observable<SolutionComment[]> {
    return this.http.get<SolutionComment[]>(`${API_BASE}/solutions/${solutionId}/comments`);
  }

  comment(solutionId: string, text: string): Observable<SolutionComment> {
    return this.http.post<SolutionComment>(`${API_BASE}/solutions/${solutionId}/comments`, { text });
  }
}
