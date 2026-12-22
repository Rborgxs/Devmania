import { Injectable, PLATFORM_ID, computed, inject, linkedSignal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AuthService } from '../../../../services/auth';

export const PROGRESS_PREFIX = 'devmania:biblioteca:';

type Progress = Record<string, number[]>;

// Módulos concluídos por trilha, salvos no navegador (por usuário). Sem backend por enquanto.
@Injectable({ providedIn: 'root' })
export class BibliotecaProgress {
  private readonly auth = inject(AuthService);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly key = computed(() => {
    const id = this.auth.player()?.userId;
    return id ? `${PROGRESS_PREFIX}${id}` : null;
  });

  // Relido do navegador sempre que muda o usuário; as marcações da visita ficam aqui.
  private readonly state = linkedSignal<Progress>(() => this.read(this.key()));

  done(trailId: string): number[] {
    return this.state()[trailId] ?? [];
  }

  isDone(trailId: string, index: number): boolean {
    return this.done(trailId).includes(index);
  }

  toggle(trailId: string, index: number): void {
    const current = new Set(this.state()[trailId] ?? []);
    if (current.has(index)) current.delete(index);
    else current.add(index);
    const next = { ...this.state(), [trailId]: [...current].sort((a, b) => a - b) };
    this.state.set(next);
    this.write(next);
  }

  private read(key: string | null): Progress {
    if (!this.browser || !key) return {};
    try {
      const raw = localStorage.getItem(key);
      const parsed: unknown = raw ? JSON.parse(raw) : {};
      if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return {};
      const clean: Progress = {};
      for (const [trail, list] of Object.entries(parsed as Record<string, unknown>)) {
        if (Array.isArray(list)) clean[trail] = list.filter((n): n is number => Number.isInteger(n));
      }
      return clean;
    } catch {
      return {};
    }
  }

  private write(progress: Progress): void {
    const key = this.key();
    if (!this.browser || !key) return;
    try {
      localStorage.setItem(key, JSON.stringify(progress));
    } catch {
      // Navegador sem espaço ou em modo privado: o progresso fica só nesta visita.
    }
  }
}
