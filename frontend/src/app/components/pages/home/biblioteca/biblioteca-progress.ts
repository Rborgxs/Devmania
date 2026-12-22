import { Injectable, PLATFORM_ID, computed, inject, linkedSignal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AuthService } from '../../../../services/auth';
import { TRAILS, linkKey, moduleLinks } from './biblioteca.data';

export const PROGRESS_PREFIX = 'devmania:biblioteca:';

// Itens vistos por trilha ("<módulo>|<url>"). Um módulo está concluído quando todos os itens dele foram vistos.
type Progress = Record<string, string[]>;

export function moduleKeys(trailId: string, index: number): string[] {
  const module = TRAILS.find(t => t.id === trailId)?.modules[index];
  return module ? moduleLinks(module).map(link => linkKey(index, link)) : [];
}

// Salvo no navegador, por usuário. Sem backend por enquanto.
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

  seenKeys(trailId: string): string[] {
    return this.state()[trailId] ?? [];
  }

  seen(trailId: string, key: string): boolean {
    return this.seenKeys(trailId).includes(key);
  }

  markSeen(trailId: string, key: string): void {
    if (!this.seen(trailId, key)) this.save(trailId, [...this.seenKeys(trailId), key]);
  }

  toggle(trailId: string, key: string): void {
    if (this.seen(trailId, key)) this.save(trailId, this.seenKeys(trailId).filter(k => k !== key));
    else this.markSeen(trailId, key);
  }

  moduleDone(trailId: string, index: number): boolean {
    const keys = moduleKeys(trailId, index);
    const seen = this.seenKeys(trailId);
    return keys.length > 0 && keys.every(k => seen.includes(k));
  }

  doneCount(trailId: string): number {
    const trail = TRAILS.find(t => t.id === trailId);
    return trail ? trail.modules.filter((_, i) => this.moduleDone(trailId, i)).length : 0;
  }

  private save(trailId: string, keys: string[]): void {
    const next = { ...this.state(), [trailId]: keys };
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
        if (!Array.isArray(list)) continue;
        const keys = new Set<string>();
        for (const item of list) {
          if (typeof item === 'string') keys.add(item);
          // Formato antigo: índice do módulo marcado à mão vale todos os itens dele.
          else if (Number.isInteger(item)) moduleKeys(trail, item as number).forEach(k => keys.add(k));
        }
        clean[trail] = [...keys];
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
