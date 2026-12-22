import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { MainLayout } from './main-layout';
import { AuthService } from '../../../services/auth';
import { WalletService } from '../../../services/wallet';
import { LayoutService } from '../../../services/layout';
import { LedgerPageDto, PlayerMe, PlayerProfileDto } from '../../../core/api/api.models';

@Component({ standalone: true, template: '<p class="page">página</p>' })
class Page {}

const ME = {
  userId: 'u1', displayName: 'ByteCavaleiro', skin: 'cavaleiro-1', gold: 1250, jewels: 12, unreadInbox: 3,
  league: { league: 'Safira', division: 3, placementDone: true, ratingVisible: true, unlockedModes: ['Fit', 'Fix'], canJoinTournaments: true },
  ratings: { fit: 812, fix: 640, style: 500, overall: 651 }, streak: { current: 12, best: 27 }, master: null
} as unknown as PlayerMe;

const PROFILE: PlayerProfileDto = {
  userId: 'u1', displayName: 'ByteCavaleiro', bio: 'Front-end de dia.', skin: 'cavaleiro-1', league: ME.league, guildTag: 'OPV',
  ratings: ME.ratings, wins: 34, losses: 21, questsSolved: 148, streak: { current: 12, best: 27 },
  master: { id: 3, name: 'Aldric', title: 'Mago', description: '', imageUrl: 'assets/characters/aldric_default.png', traits: [] },
  masterSince: '2026-12-02T12:00:00Z', pet: { itemId: 19, name: 'Bolacha', assetUrl: 'gato', sad: false, lastCaredAt: new Date(Date.now() - 2 * 3600_000).toISOString() },
  createdAt: '2026-11-18T12:00:00Z'
};

function page(total: number, pageNumber = 1): LedgerPageDto {
  return {
    page: pageNumber, pageSize: 7, total,
    items: [
      { id: 2, createdAt: new Date().toISOString(), currency: 'Gold', amount: 20, reason: 'QuestReward', description: 'Quest média: O mapa do tesouro' },
      { id: 1, createdAt: '2026-12-15T12:00:00Z', currency: 'Jewel', amount: 12, reason: 'TournamentPrize', description: 'Prêmio do torneio' }
    ]
  };
}

describe('MainLayout', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          {
            path: '',
            component: MainLayout,
            children: [
              { path: 'masmorra', data: { backdrop: 'masmorra', fullBleed: true }, component: Page },
              { path: 'ligas', data: { scroll: true }, component: Page },
              { path: 'oficina', data: { scroll: true }, component: Page },
              { path: 'arena', component: Page },
              { path: 'predio', data: { hud: false }, component: Page },
              { path: 'mundo', data: { fullBleed: true, top: false }, component: Page }
            ]
          }
        ])
      ]
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).setPlayer(ME);
    TestBed.inject(WalletService).setBalance(1250, 12);
  });

  async function open(url = '/masmorra') {
    const harness = await RouterTestingHarness.create(url);
    harness.detectChanges();
    const el = harness.fixture.nativeElement as HTMLElement;
    return { harness, el, $: (s: string) => el.querySelector<HTMLElement>(s) };
  }

  function dialog(el: HTMLElement) {
    return el.querySelector('[role="dialog"]');
  }

  it('shows the top bar, the page and the HUD', async () => {
    const { el, $ } = await open();
    expect($('.top__name')!.textContent!.trim()).toBe('ByteCavaleiro');
    expect($('.top__league')!.textContent!.trim()).toBe('Safira III');
    expect($('.top__badge')!.textContent!.trim()).toBe('3');
    expect($('.top__treasure')!.textContent).toContain('1.250');
    expect(el.querySelector('.page')).not.toBeNull();
    expect(el.querySelector('nav[aria-label="Navegação principal"]')).not.toBeNull();
  });

  it('gives the Masmorra its own backdrop and a page without scroll; other screens keep the padded page', async () => {
    const { harness, $ } = await open('/masmorra');
    expect($('.layout')!.getAttribute('data-backdrop')).toBe('masmorra');
    expect($('.layout__page')!.classList.contains('layout__page--bleed')).toBe(true);

    await harness.navigateByUrl('/ligas');
    harness.detectChanges();
    expect($('.layout')!.getAttribute('data-backdrop')).toBe('default');
    expect($('.layout__page')!.classList.contains('layout__page--bleed')).toBe(false);
  });

  it('never scrolls the page; long secondary screens scroll inside their own container', async () => {
    const { harness, $ } = await open('/arena');
    expect(getComputedStyle($('.layout__page')!).overflow).toBe('hidden');
    expect($('.layout__scroll')).toBeNull();

    await harness.navigateByUrl('/ligas');
    harness.detectChanges();
    const inner = $('.layout__scroll')!;
    expect(inner.querySelector('.page')).not.toBeNull();
    expect(getComputedStyle(inner).overflowY).toBe('auto');
  });

  it('keeps /ligas and /oficina out of the HUD (no active item)', async () => {
    const { harness, el } = await open('/ligas');
    expect(el.querySelector('.hud__item--active')).toBeNull();
    await harness.navigateByUrl('/oficina');
    harness.detectChanges();
    expect(el.querySelector('.hud__item--active')).toBeNull();
  });

  it('on the map (data: { top: false }) hides the top bar but keeps the HUD', async () => {
    const { harness, el, $ } = await open('/mundo');
    expect($('app-top-bar')).toBeNull();
    expect($('.layout')!.classList.contains('layout--no-top')).toBe(true);
    expect(el.querySelector('nav[aria-label="Navegação principal"]')).not.toBeNull();

    await harness.navigateByUrl('/arena');
    harness.detectChanges();
    expect($('app-top-bar')).not.toBeNull();
  });

  it('hides the HUD with data: { hud: false } and with LayoutService.hideHud()', async () => {
    const { harness, el, $ } = await open('/arena');
    const hud = () => el.querySelector('app-hud') as HTMLElement;
    expect(hud().hidden).toBe(false);

    await harness.navigateByUrl('/predio');
    harness.detectChanges();
    expect(hud().hidden).toBe(true);
    expect($('.layout')!.classList.contains('layout--no-hud')).toBe(true);

    await harness.navigateByUrl('/arena');
    harness.detectChanges();
    expect(hud().hidden).toBe(false);

    const layout = TestBed.inject(LayoutService);
    layout.hideHud();
    harness.detectChanges();
    expect(hud().hidden).toBe(true);
    layout.showHud();
    harness.detectChanges();
    expect(hud().hidden).toBe(false);
  });

  it('opens the profile from the avatar and closes it with ×, Esc and a click outside', async () => {
    const { harness, el, $ } = await open();

    const openProfile = () => {
      $('[data-testid="open-profile"]')!.click();
      harness.detectChanges();
      http.expectOne(r => r.url.endsWith('/players/me/profile')).flush(PROFILE);
      harness.detectChanges();
    };

    openProfile();
    expect(dialog(el)!.getAttribute('aria-modal')).toBe('true');
    expect($('.profile__name')!.textContent!.trim()).toBe('ByteCavaleiro');
    expect($('.profile__guild')!.textContent!.trim()).toBe('[OPV]');
    expect(Array.from(el.querySelectorAll('.stat strong')).map(s => s.textContent!.trim())).toEqual(['34/21', '148', '12', '27']);
    expect(el.querySelector('.bar[data-mode="style"]')!.classList.contains('bar--locked')).toBe(true);
    expect(el.querySelector('.bar[data-mode="fit"]')!.classList.contains('bar--locked')).toBe(false);
    expect($('.companion--pet')!.textContent).toContain('Feliz · cuidado há 2 h');
    expect($('.profile__since')!.textContent).toContain('18/11/2026');

    $('.dialog__close')!.click();
    harness.detectChanges();
    expect(dialog(el)).toBeNull();

    openProfile();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    harness.detectChanges();
    expect(dialog(el)).toBeNull();

    openProfile();
    $('[data-testid="dialog-backdrop"]')!.click();
    harness.detectChanges();
    expect(dialog(el)).toBeNull();
  });

  it('keeps the focus inside the dialog', async () => {
    const { harness, el, $ } = await open();
    $('[data-testid="open-profile"]')!.click();
    harness.detectChanges();
    http.expectOne(r => r.url.endsWith('/players/me/profile')).flush(PROFILE);
    harness.detectChanges();

    const focusables = Array.from(dialog(el)!.querySelectorAll<HTMLElement>('button:not([disabled])'));
    const last = focusables[focusables.length - 1];
    last.focus();
    const tab = new KeyboardEvent('keydown', { key: 'Tab', cancelable: true });
    document.dispatchEvent(tab);
    expect(tab.defaultPrevented).toBe(true);
    expect(document.activeElement).toBe(focusables[0]);

    const back = new KeyboardEvent('keydown', { key: 'Tab', shiftKey: true, cancelable: true });
    document.dispatchEvent(back);
    expect(document.activeElement).toBe(last);
  });

  it('opens the Treasure: balances, history tabs, paging and the closed jewel market', async () => {
    const { harness, el, $ } = await open();
    $('[data-testid="open-treasure"]')!.click();
    harness.detectChanges();

    const first = http.expectOne(r => r.url.endsWith('/players/me/ledger'));
    expect(first.request.params.get('currency')).toBeNull();
    expect(first.request.params.get('page')).toBe('1');
    first.flush(page(10));
    harness.detectChanges();

    expect(Array.from(el.querySelectorAll('.balance__value')).map(v => v.textContent!.trim())).toEqual(['1.250', '12']);
    const rows = Array.from(el.querySelectorAll('.ledger__row'));
    expect(rows[0].textContent).toContain('hoje');
    expect(rows[0].querySelector('.ledger__amount')!.classList.contains('ledger__amount--in')).toBe(true);
    expect(rows[0].textContent).toContain('+20');
    expect(rows[1].textContent).toContain('15/12');

    const soon = $('.treasure__soon') as HTMLButtonElement;
    expect(soon.disabled).toBe(true);
    expect(soon.textContent!.trim()).toBe('Em breve');

    const olderButton = Array.from(el.querySelectorAll<HTMLButtonElement>('.treasure__pager button')).find(b => b.textContent!.includes('antigos'))!;
    olderButton.click();
    harness.detectChanges();
    const second = http.expectOne(r => r.url.endsWith('/players/me/ledger'));
    expect(second.request.params.get('page')).toBe('2');
    second.flush(page(10, 2));
    harness.detectChanges();

    const jewelTab = Array.from(el.querySelectorAll<HTMLButtonElement>('[role="tab"]')).find(t => t.textContent!.trim() === 'Só joias')!;
    jewelTab.click();
    harness.detectChanges();
    const jewels = http.expectOne(r => r.url.endsWith('/players/me/ledger'));
    expect(jewels.request.params.get('currency')).toBe('Jewel');
    expect(jewels.request.params.get('page')).toBe('1');
    expect(jewelTab.getAttribute('aria-selected')).toBe('true');
  });
});
