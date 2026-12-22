import { Component, HostListener, OnInit, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { SolutionsApi } from '../../../core/api/solutions-api';
import { NextQuest, Solution, SolutionComment, SolutionFilter, SolutionsPage } from '../../../core/api/solutions.models';
import { ProgrammingLanguage } from '../../../core/api/api.models';
import { toApiError } from '../../../core/api/api-error';
import { LANGUAGE_SHORT } from '../../../services/battle-state';
import { CodeHighlight } from '../../../shared/code-highlight/code-highlight';
import { PxIcon } from '../../../shared/px-icon/px-icon';
import { masterProfileSrc } from '../home/duel/duel-format';

interface Thread {
  loading: boolean;
  items: SolutionComment[];
  draft: string;
  sending: boolean;
}

const RIGHT_KEY = 'devmania.solucoes.direita.recolhida';
const LEFT_KEY = 'devmania.solucoes.esquerda.recolhida';
const PAGE_SIZE = 10;

// Soluções da quest: Mestre e filtros à esquerda, cartões no centro e as próximas quests à direita.
@Component({
  selector: 'app-solucoes',
  standalone: true,
  imports: [CodeHighlight, PxIcon],
  host: { id: 'solucoes' },
  templateUrl: './solucoes.html',
  styleUrl: './solucoes.css'
})
export class Solucoes implements OnInit {
  private readonly api = inject(SolutionsApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  readonly questId = signal(0);
  readonly data = signal<SolutionsPage | null>(null);
  readonly items = signal<Solution[]>([]);
  readonly loading = signal(true);
  readonly loadingMore = signal(false);
  readonly error = signal<string | null>(null);

  readonly filter = signal<SolutionFilter>('Likes');
  readonly language = signal<ProgrammingLanguage | null>(null);
  readonly leftCollapsed = signal(false);
  readonly rightCollapsed = signal(false);
  readonly myCodeOpen = signal(false);
  readonly threads = signal<Record<string, Thread>>({});

  readonly languageShort = LANGUAGE_SHORT;
  readonly filters: { id: SolutionFilter; label: string }[] = [
    { id: 'Likes', label: 'Mais curtidas' },
    { id: 'Used', label: 'Mais usadas' },
    { id: 'Mine', label: 'Eu' }
  ];

  readonly mentorImage = computed(() => masterProfileSrc(this.data()?.mentor?.imageUrl));
  readonly hasMore = computed(() => this.items().length < (this.data()?.total ?? 0));
  readonly totalLabel = computed(() => {
    const total = this.data()?.total ?? 0;
    return total === 1 ? '1 solução' : `${total.toLocaleString('pt-BR')} soluções`;
  });

  ngOnInit(): void {
    if (this.isBrowser) {
      this.rightCollapsed.set(localStorage.getItem(RIGHT_KEY) === '1');
      this.leftCollapsed.set(localStorage.getItem(LEFT_KEY) === '1');
    }
    this.route.paramMap.subscribe(params => {
      this.questId.set(Number(params.get('questId')));
      this.language.set(null);
      this.load();
    });
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.list(this.questId(), this.filter(), this.language(), 1, PAGE_SIZE).subscribe({
      next: page => {
        this.data.set(page);
        this.items.set(page.items);
        // Primeira vez: a linguagem da minha solução (ou a primeira da quest).
        if (this.language() === null && page.languages.length) {
          this.language.set(page.mine?.language ?? page.languages[0]);
          this.load();
          return;
        }
        this.loading.set(false);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      }
    });
  }

  loadMore(): void {
    const page = this.data();
    if (!page || this.loadingMore()) return;
    this.loadingMore.set(true);
    this.api.list(this.questId(), this.filter(), this.language(), page.page + 1, PAGE_SIZE).subscribe({
      next: next => {
        this.data.set(next);
        this.items.update(items => [...items, ...next.items]);
        this.loadingMore.set(false);
      },
      error: err => {
        this.error.set(toApiError(err).message);
        this.loadingMore.set(false);
      }
    });
  }

  setFilter(filter: SolutionFilter): void {
    if (filter === this.filter()) return;
    this.filter.set(filter);
    this.load();
  }

  setLanguage(language: ProgrammingLanguage): void {
    if (language === this.language()) return;
    this.language.set(language);
    this.load();
  }

  toggleLike(solution: Solution): void {
    this.api.like(solution.id).subscribe({
      next: response => this.patch(solution.id, { likes: response.likes, likedByMe: response.liked }),
      error: err => this.error.set(toApiError(err).message)
    });
  }

  toggleComments(solution: Solution): void {
    const current = this.threads()[solution.id];
    if (current) {
      this.threads.update(t => {
        const copy = { ...t };
        delete copy[solution.id];
        return copy;
      });
      return;
    }
    this.setThread(solution.id, { loading: true, items: [], draft: '', sending: false });
    this.api.comments(solution.id).subscribe({
      next: items => this.setThread(solution.id, { ...this.threads()[solution.id], loading: false, items }),
      error: err => {
        this.setThread(solution.id, { ...this.threads()[solution.id], loading: false });
        this.error.set(toApiError(err).message);
      }
    });
  }

  setDraft(solutionId: string, draft: string): void {
    this.setThread(solutionId, { ...this.threads()[solutionId], draft });
  }

  sendComment(solution: Solution): void {
    const thread = this.threads()[solution.id];
    const text = thread?.draft.trim();
    if (!thread || !text || thread.sending) return;
    this.setThread(solution.id, { ...thread, sending: true });
    this.api.comment(solution.id, text).subscribe({
      next: comment => {
        const latest = this.threads()[solution.id];
        this.setThread(solution.id, { ...latest, sending: false, draft: '', items: [...latest.items, comment] });
        this.patch(solution.id, { comments: solution.comments + 1 });
      },
      error: err => {
        this.setThread(solution.id, { ...this.threads()[solution.id], sending: false });
        this.error.set(toApiError(err).message);
      }
    });
  }

  toggleRight(): void {
    const collapsed = !this.rightCollapsed();
    this.rightCollapsed.set(collapsed);
    if (this.isBrowser) localStorage.setItem(RIGHT_KEY, collapsed ? '1' : '0');
  }

  toggleLeft(): void {
    const collapsed = !this.leftCollapsed();
    this.leftCollapsed.set(collapsed);
    if (this.isBrowser) localStorage.setItem(LEFT_KEY, collapsed ? '1' : '0');
  }

  goNext(): void {
    const next = this.data()?.nextQuests[0];
    void this.router.navigateByUrl(next ? this.questUrl(next) : '/masmorra');
  }

  questUrl(quest: NextQuest): string {
    return quest.kind === 'Weekly' ? `/desafio-semanal/${quest.questId}` : `/batalha/${quest.questId}`;
  }

  openQuest(quest: NextQuest): void {
    void this.router.navigateByUrl(this.questUrl(quest));
  }

  back(): void {
    void this.router.navigate(['/batalha', this.questId()]);
  }

  difficultyLabel(quest: NextQuest): string {
    if (quest.kind === 'Weekly') return `Semanal · nível ${quest.dayLevel}`;
    return quest.difficulty === 'Easy' ? 'Fácil' : quest.difficulty === 'Medium' ? 'Médio' : 'Difícil';
  }

  levelClass(quest: NextQuest): string {
    if (quest.kind === 'Weekly') return 'px-level--medium';
    return quest.difficulty === 'Easy' ? 'px-level--easy' : quest.difficulty === 'Medium' ? 'px-level--medium' : 'px-level--hard';
  }

  // Cor da moldura do avatar, fixa por jogador.
  avatarTone(userId: string): string {
    const tones = ['#4f6aa8', '#b3452f', '#3f8f45', '#7b5bb5', '#c9a23a'];
    let hash = 0;
    for (const c of userId) hash = (hash * 31 + c.charCodeAt(0)) >>> 0;
    return tones[hash % tones.length];
  }

  levelText(quest: NextQuest): string {
    if (quest.kind === 'Weekly') return `SEMANAL · NÍVEL ${quest.dayLevel}`;
    return quest.difficulty === 'Easy' ? 'FÁCIL' : quest.difficulty === 'Medium' ? 'MÉDIO' : 'DIFÍCIL';
  }

  initials(name: string): string {
    return name.split(/\s+/).filter(Boolean).slice(0, 2).map(p => p[0]!.toUpperCase()).join('');
  }

  @HostListener('document:keydown.escape')
  closeMyCode(): void {
    this.myCodeOpen.set(false);
  }

  private patch(id: string, change: Partial<Solution>): void {
    this.items.update(items => items.map(s => (s.id === id ? { ...s, ...change } : s)));
  }

  private setThread(id: string, thread: Thread): void {
    this.threads.update(t => ({ ...t, [id]: thread }));
  }
}
