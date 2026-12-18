import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { MatchFoundDto, MatchSummaryDto, PlacementStatusDto, ReportReason } from './duel.models';

/**
 * Partes REST dos duelos: histórico, resumo da partida, denúncia depois do fim e colocação.
 * A partida ao vivo e a fila usam os hubs (core/realtime).
 */
@Injectable({ providedIn: 'root' })
export class DuelApi {
  private readonly http = inject(HttpClient);

  history(): Observable<MatchSummaryDto[]> {
    return this.http.get<MatchSummaryDto[]>(`${API_BASE}/matches/history`);
  }

  /** Imagem de referência do Style (a rota pede o JWT, então vem como blob pelo HttpClient). */
  styleImage(url: string): Observable<Blob> {
    return this.http.get(url, { responseType: 'blob' });
  }

  match(id: string): Observable<MatchSummaryDto> {
    return this.http.get<MatchSummaryDto>(`${API_BASE}/matches/${id}`);
  }

  report(id: string, reason: ReportReason, comment: string | null): Observable<void> {
    return this.http.post<void>(`${API_BASE}/matches/${id}/report`, { reason, comment });
  }

  placementStatus(): Observable<PlacementStatusDto> {
    return this.http.get<PlacementStatusDto>(`${API_BASE}/placement`);
  }

  startPlacement(): Observable<MatchFoundDto> {
    return this.http.post<MatchFoundDto>(`${API_BASE}/placement/start`, {});
  }
}
