import { Component, computed, inject, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NgTemplateOutlet } from '@angular/common';
import { BuildingShell } from '../../../../shared/building-shell/building-shell';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { SheetPreview } from '../../../../shared/sheet-preview/sheet-preview';
import { AuthService } from '../../../../services/auth';
import { StudyLink, TRAILS, Trail, faviconUrl, isInternal, linkDomain, linkKey, linkUrl, thumbnailUrl } from './biblioteca.data';
import { BibliotecaProgress } from './biblioteca-progress';
import { roadmapPath, roadmapPoints } from './biblioteca-roadmap';

export type MilestoneStatus = 'done' | 'current' | 'todo';

interface LinkItem {
  link: StudyLink;
  key: string;
  url: string;
  internal: boolean;
  domain: string;
  thumb: string | null;
  favicon: string | null;
}

// Biblioteca: trilhas de estudo (livro aberto), o roadmap de cada trilha e o checklist de cada módulo.
@Component({
  selector: 'app-biblioteca',
  standalone: true,
  imports: [BuildingShell, PxIcon, RouterLink, NgTemplateOutlet, SheetPreview],
  templateUrl: './biblioteca.html',
  styleUrl: './biblioteca.css'
})
export class Biblioteca {
  readonly closed = output<void>();
  readonly progress = inject(BibliotecaProgress);
  private readonly auth = inject(AuthService);

  readonly trails = TRAILS;
  // No livro aberto, as trilhas se alternam entre a página esquerda e a direita.
  readonly leftTrails = TRAILS.filter((_, i) => i % 2 === 0);
  readonly rightTrails = TRAILS.filter((_, i) => i % 2 === 1);
  readonly trail = signal<Trail | null>(null);
  readonly selected = signal(0);
  readonly skin = computed(() => this.auth.player()?.skin ?? null);
  private readonly brokenIcons = signal<ReadonlySet<string>>(new Set());

  readonly speech = computed(() =>
    this.trail()
      ? 'Siga o caminho! Abra cada pergaminho do módulo e ele se completa sozinho.'
      : 'Olá! Cada trilha é um caminho de estudo. Qual vai ser a sua?');

  readonly module = computed(() => this.trail()?.modules[this.selected()] ?? null);

  readonly sections = computed(() => {
    const m = this.module();
    if (!m) return [];
    const index = this.selected();
    const item = (link: StudyLink): LinkItem => ({
      link,
      key: linkKey(index, link),
      url: linkUrl(link),
      internal: isInternal(link),
      domain: linkDomain(link),
      thumb: link.kind === 'video' ? thumbnailUrl(link) : null,
      favicon: link.kind === 'page' ? faviconUrl(link) : null
    });
    return [
      { title: 'Documentação', items: m.docs.map(item) },
      { title: 'Vídeos gratuitos', items: m.videos.map(item) },
      { title: 'Práticas e certificações', items: m.practice.map(item) }
    ].filter(s => s.items.length > 0);
  });

  readonly seenCount = computed(() => {
    const t = this.trail();
    if (!t) return 0;
    return this.sections().flatMap(s => s.items).filter(i => this.progress.seen(t.id, i.key)).length;
  });
  readonly totalCount = computed(() => this.sections().reduce((sum, s) => sum + s.items.length, 0));

  readonly points = computed(() => roadmapPoints(this.trail()?.modules.length ?? 0));
  readonly path = computed(() => roadmapPath(this.points()));
  // Trecho aceso: do começo até o marco atual.
  readonly litPath = computed(() => {
    const t = this.trail();
    return t ? roadmapPath(this.points().slice(0, this.currentIndex(t) + 1)) : '';
  });

  doneCount(trail: Trail): number {
    return this.progress.doneCount(trail.id);
  }

  percent(trail: Trail): number {
    return Math.round((this.doneCount(trail) / trail.modules.length) * 100);
  }

  // Primeiro módulo ainda não concluído; com tudo concluído, o último.
  currentIndex(trail: Trail): number {
    const index = trail.modules.findIndex((_, i) => !this.progress.moduleDone(trail.id, i));
    return index === -1 ? trail.modules.length - 1 : index;
  }

  status(index: number): MilestoneStatus {
    const trail = this.trail()!;
    if (this.progress.moduleDone(trail.id, index)) return 'done';
    return index === this.currentIndex(trail) ? 'current' : 'todo';
  }

  statusLabel(index: number): string {
    return { done: 'concluído', current: 'atual', todo: 'a fazer' }[this.status(index)];
  }

  isSeen(item: LinkItem): boolean {
    const t = this.trail();
    return !!t && this.progress.seen(t.id, item.key);
  }

  // Abrir o link (nova aba ou rota interna) marca o item como visto.
  opened(item: LinkItem): void {
    const t = this.trail();
    if (t) this.progress.markSeen(t.id, item.key);
  }

  toggleSeen(item: LinkItem): void {
    const t = this.trail();
    if (t) this.progress.toggle(t.id, item.key);
  }

  iconBroken(url: string | null): boolean {
    return !url || this.brokenIcons().has(url);
  }

  iconFailed(url: string | null): void {
    if (url) this.brokenIcons.update(set => new Set(set).add(url));
  }

  open(trail: Trail): void {
    this.trail.set(trail);
    this.selected.set(this.currentIndex(trail));
  }

  back(): void {
    if (this.trail()) this.trail.set(null);
    else this.closed.emit();
  }
}
