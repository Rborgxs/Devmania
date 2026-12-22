import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from './api-error';
import { PetCareAction, PetCareResultDto, PetDto } from './world.models';

@Injectable({ providedIn: 'root' })
export class PetApi {
  private readonly http = inject(HttpClient);

  list(): Observable<PetDto[]> {
    return this.http.get<PetDto[]>(`${API_BASE}/pets`);
  }

  rename(itemId: number, name: string): Observable<PetDto> {
    return this.http.put<PetDto>(`${API_BASE}/pets/${itemId}/name`, { name });
  }

  care(itemId: number, action: PetCareAction): Observable<PetCareResultDto> {
    return this.http.post<PetCareResultDto>(`${API_BASE}/pets/${itemId}/care`, { action });
  }
}
