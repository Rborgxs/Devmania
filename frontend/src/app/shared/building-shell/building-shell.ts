import { AfterViewInit, Component, ElementRef, OnDestroy, OnInit, PLATFORM_ID, computed, inject, input, output, viewChild } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { AuthService } from '../../services/auth';
import { WalletService } from '../../services/wallet';
import { SoundService } from '../../services/sfx';
import { LayoutService } from '../../services/layout';
import { PxIcon } from '../px-icon/px-icon';
import { thousands } from '../league-label';
import { masterProfileSrc } from '../../components/pages/home/duel/duel-format';

export type BuildingScene = 'biblioteca' | 'academia' | 'veterinario' | 'shopping';

// Moldura das telas de prédio: "Voltar", saldo, o mestre no balcão com o balão de fala e o painel principal.
// Cobre a tela toda (topo e HUD) e fecha com Esc.
@Component({
  selector: 'app-building-shell',
  standalone: true,
  imports: [PxIcon],
  host: { '(document:keydown.escape)': 'onEscape($event)' },
  templateUrl: './building-shell.html',
  styleUrl: './building-shell.css'
})
export class BuildingShell implements OnInit, AfterViewInit, OnDestroy {
  readonly scene = input.required<BuildingScene>();
  readonly heading = input.required<string>();
  readonly speech = input('');
  readonly backLabel = input('Voltar ao mapa');
  readonly showJewels = input(false);
  readonly back = output<void>();

  private readonly auth = inject(AuthService);
  private readonly layout = inject(LayoutService);
  private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly el = inject(ElementRef).nativeElement as HTMLElement;
  readonly wallet = inject(WalletService);
  readonly fmt = thousands;

  private readonly title = viewChild<ElementRef<HTMLElement>>('title');

  readonly masterName = computed(() => this.auth.player()?.master?.name ?? 'Mestre');
  readonly masterImage = computed(() => masterProfileSrc(this.auth.player()?.master?.imageUrl));

  private readonly sound = inject(SoundService);

  ngOnInit(): void {
    this.layout.hideHud();
    if (this.browser) this.sound.play('open');
  }

  ngAfterViewInit(): void {
    if (this.browser) this.title()?.nativeElement.focus();
  }

  ngOnDestroy(): void {
    this.layout.showHud();
    // Voltar ao mapa, Sair ou Esc: a tela do prédio fecha com o mesmo som.
    if (this.browser) this.sound.play('close');
  }

  onEscape(event: Event): void {
    // Um diálogo aberto por cima (o inbox, por exemplo) trata o próprio Esc.
    if ((event.target as Element | null)?.closest?.('[role="dialog"]')) return;
    // No mapa, o Mundo fecha a camada de cima (uma por Esc).
    if (this.el.closest('#mundo')) return;
    event.preventDefault();
    this.back.emit();
  }
}
