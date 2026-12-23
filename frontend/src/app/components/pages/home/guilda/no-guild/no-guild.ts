import { Component, DestroyRef, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { Subject, debounceTime, switchMap, of, catchError } from 'rxjs';
import { GuildApi } from '../../../../../core/api/guild-api';
import { EMBLEM_COLORS, EMBLEM_ICONS, GuildAvailability, GuildInvite, GuildSummary, MyGuild } from '../../../../../core/api/guild.models';
import { toApiError } from '../../../../../core/api/api-error';
import { WalletService } from '../../../../../services/wallet';
import { PxIcon } from '../../../../../shared/px-icon/px-icon';
import { GuildEmblem } from '../emblem/emblem';
import { PriceShortfall, formatPrice, shortfallTitle } from '../../../../../shared/price/price';
import { SoundService } from '../../../../../services/sfx';

// Sem guilda: convites recebidos, a busca de guildas e a criação (100 de ouro, nome e tag únicos, emblema).
@Component({
  selector: 'app-guild-none',
  standalone: true,
  imports: [PxIcon, GuildEmblem, PriceShortfall],
  templateUrl: './no-guild.html',
  styleUrl: './no-guild.css'
})
export class NoGuild implements OnInit {
  private readonly api = inject(GuildApi);
  private readonly wallet = inject(WalletService);
  private readonly checks = new Subject<{ name: string; tag: string }>();

  readonly creationCost = input(100);
  private readonly sound = inject(SoundService);
  readonly joined = output<MyGuild>();

  readonly icons = EMBLEM_ICONS;
  readonly colors = Object.entries(EMBLEM_COLORS).map(([id, hex]) => ({ id, hex }));
  readonly invites = signal<GuildInvite[]>([]);
  readonly results = signal<GuildSummary[]>([]);
  readonly query = signal('');
  readonly name = signal('');
  readonly tag = signal('');
  readonly description = signal('');
  readonly icon = signal<string>('shield');
  readonly color = signal('azul');
  readonly availability = signal<GuildAvailability>({ nameTaken: false, tagTaken: false });
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  readonly missingGold = computed(() => Math.max(0, this.creationCost() - this.wallet.coins()));
  readonly coins = computed(() => this.wallet.coins());
  readonly costLabel = computed(() => formatPrice(this.creationCost()));
  readonly shortfall = computed(() => shortfallTitle(this.creationCost(), this.wallet.coins()));
  readonly canCreate = computed(() =>
    !this.busy() && this.missingGold() === 0 && this.name().trim().length >= 3 && /^[A-Z0-9]{2,4}$/.test(this.tag().trim())
    && !this.availability().nameTaken && !this.availability().tagTaken);

  constructor() {
    const subscription = this.checks.pipe(
      debounceTime(350),
      switchMap(({ name, tag }) => (name || tag ? this.api.availability(name, tag).pipe(catchError(() => of(null))) : of(null)))
    ).subscribe(result => this.availability.set(result ?? { nameTaken: false, tagTaken: false }));
    inject(DestroyRef).onDestroy(() => subscription.unsubscribe());
  }

  ngOnInit(): void {
    this.api.invites().subscribe({ next: list => this.invites.set(list), error: () => this.invites.set([]) });
    this.search();
  }

  search(): void {
    this.api.search(this.query().trim()).subscribe({ next: list => this.results.set(list), error: () => this.results.set([]) });
  }

  setName(value: string): void {
    this.name.set(value);
    this.check();
  }

  setTag(value: string): void {
    this.tag.set(value.toUpperCase());
    this.check();
  }

  join(guild: GuildSummary): void {
    if (this.busy() || guild.members >= guild.maxMembers) return;
    this.busy.set(true);
    this.error.set(null);
    this.api.join(guild.id).subscribe({
      next: mine => {
        this.busy.set(false);
        if (mine.guild) this.joined.emit(mine);
      },
      error: err => {
        this.busy.set(false);
        this.error.set(toApiError(err).message);
      }
    });
  }

  answer(invite: GuildInvite, accept: boolean): void {
    this.busy.set(true);
    this.error.set(null);
    const request = accept ? this.api.acceptInvite(invite.id) : this.api.declineInvite(invite.id);
    request.subscribe({
      next: mine => {
        this.busy.set(false);
        this.invites.update(list => list.filter(i => i.id !== invite.id));
        if (accept && mine.guild) this.joined.emit(mine);
      },
      error: err => {
        this.busy.set(false);
        this.error.set(toApiError(err).message);
      }
    });
  }

  create(): void {
    if (!this.canCreate()) return;
    this.busy.set(true);
    this.error.set(null);
    this.api.create(this.name().trim(), this.tag().trim(), this.description().trim(), this.icon(), this.color()).subscribe({
      next: mine => {
        this.busy.set(false);
        this.wallet.setBalance(this.wallet.coins() - this.creationCost());
        this.sound.play('buy');
        this.joined.emit(mine);
      },
      error: err => {
        this.busy.set(false);
        this.sound.play('error');
        this.error.set(toApiError(err).message);
      }
    });
  }

  private check(): void {
    this.availability.set({ nameTaken: false, tagTaken: false });
    this.checks.next({ name: this.name().trim(), tag: this.tag().trim() });
  }
}
