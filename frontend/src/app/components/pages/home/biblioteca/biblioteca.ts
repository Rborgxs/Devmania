import { Component, computed, inject, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NgTemplateOutlet } from '@angular/common';
import { BuildingShell } from '../../../../shared/building-shell/building-shell';
import { PxIcon } from '../../../../shared/px-icon/px-icon';
import { StudyLink, TRAILS, Trail } from './biblioteca.data';
import { BibliotecaProgress } from './biblioteca-progress';

// Biblioteca: trilhas de estudo (livro aberto) e o roadmap de cada trilha com os links.
@Component({
  selector: 'app-biblioteca',
  standalone: true,
  imports: [BuildingShell, PxIcon, RouterLink, NgTemplateOutlet],
  templateUrl: './biblioteca.html',
  styleUrl: './biblioteca.css'
})
export class Biblioteca {
  readonly closed = output<void>();
  readonly progress = inject(BibliotecaProgress);

  readonly trails = TRAILS;
  // No livro aberto, as trilhas se alternam entre a página esquerda e a direita.
  readonly leftTrails = TRAILS.filter((_, i) => i % 2 === 0);
  readonly rightTrails = TRAILS.filter((_, i) => i % 2 === 1);
  readonly trail = signal<Trail | null>(null);
  readonly selected = signal(0);

  readonly speech = computed(() =>
    this.trail()
      ? 'Aqui está o caminho. Clique num módulo para ver os pergaminhos.'
      : 'Olá! Cada trilha é um caminho de estudo. Qual vai ser a sua?');

  readonly module = computed(() => this.trail()?.modules[this.selected()] ?? null);
  readonly sections = computed(() => {
    const m = this.module();
    if (!m) return [];
    return [
      { title: 'Documentação', links: m.docs },
      { title: 'Vídeos gratuitos', links: m.videos },
      { title: 'Práticas e certificações', links: m.practice }
    ].filter(s => s.links.length > 0);
  });

  doneCount(trail: Trail): number {
    return this.progress.done(trail.id).filter(i => i < trail.modules.length).length;
  }

  percent(trail: Trail): number {
    return Math.round((this.doneCount(trail) / trail.modules.length) * 100);
  }

  // Primeiro módulo ainda não concluído (o "atual" do roadmap).
  currentIndex(trail: Trail): number {
    const done = this.progress.done(trail.id);
    const index = trail.modules.findIndex((_, i) => !done.includes(i));
    return index === -1 ? trail.modules.length - 1 : index;
  }

  status(index: number): 'done' | 'current' | 'todo' {
    const trail = this.trail()!;
    if (this.progress.isDone(trail.id, index)) return 'done';
    return index === this.selected() ? 'current' : 'todo';
  }

  open(trail: Trail): void {
    this.trail.set(trail);
    this.selected.set(this.currentIndex(trail));
  }

  toggleDone(): void {
    const trail = this.trail();
    if (trail) this.progress.toggle(trail.id, this.selected());
  }

  isInternal(link: StudyLink): boolean {
    return link.url.startsWith('/');
  }

  back(): void {
    if (this.trail()) this.trail.set(null);
    else this.closed.emit();
  }
}
