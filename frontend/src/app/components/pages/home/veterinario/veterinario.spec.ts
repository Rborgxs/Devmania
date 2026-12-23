import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { Veterinario } from './veterinario';
import { WalletService } from '../../../../services/wallet';
import { LayoutService } from '../../../../services/layout';
import { PetDto } from '../../../../core/api/world.models';

const cat: PetDto = { itemId: 9, name: 'Bolacha', nickname: null, rarity: 'Rare', assetUrl: 'gato', hunger: 80, happiness: 90, sad: false, equipped: true, canPlayAt: null };
const pig: PetDto = { itemId: 5, name: 'Torresmo', nickname: null, rarity: 'Uncommon', assetUrl: 'porquinho', hunger: 22, happiness: 60, sad: true, equipped: false, canPlayAt: null };

describe('Veterinario', () => {
  let http: HttpTestingController;

  function open(pets: PetDto[] = [cat, pig], mode: 'map' | 'route' = 'map') {
    TestBed.configureTestingModule({ imports: [Veterinario] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(WalletService).setBalance(1250, 0);
    const fixture = TestBed.createComponent(Veterinario);
    fixture.componentRef.setInput('mode', mode);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/pets')).flush(pets);
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('lists the pets with species and mood, starting on the sad one, and hides the HUD', () => {
    const { el } = open();
    expect(TestBed.inject(LayoutService).hudHidden()).toBe(true);
    const items = Array.from(el.querySelectorAll('.pet'));
    expect(items[0].textContent).toContain('Com você');
    expect(items[1].textContent).toContain('Porco · Triste');
    expect(el.querySelector('.stage__name')!.textContent).toContain('Torresmo');
    expect(el.querySelector('.stage__speech')!.textContent).toContain('Oinc... tô com fome.');
    expect(el.querySelector('.humor__value')!.textContent).toContain('22/100');
    expect(el.querySelector('.building__speech')!.textContent).toContain('O Torresmo está tristinho');
  });

  it('feeds the pet and updates the wallet', () => {
    const { fixture, el } = open();
    (el.querySelector('.action--feed') as HTMLButtonElement).click();
    const req = http.expectOne(r => r.url.endsWith('/pets/5/care'));
    expect(req.request.body).toEqual({ action: 'Feed' });
    req.flush({ pet: { ...pig, hunger: 45, sad: false }, wallet: { gold: 1245, jewels: 0 } });
    fixture.detectChanges();
    expect(TestBed.inject(WalletService).coins()).toBe(1245);
    expect(el.querySelector('.humor__value')!.textContent).toContain('Bem');
  });

  it('without gold, Alimentar keeps the real price, is disabled and shows the balance in red', () => {
    const { fixture, el } = open();
    TestBed.inject(WalletService).setBalance(2, 0);
    fixture.detectChanges();
    const feed = el.querySelector('.action--feed') as HTMLButtonElement;
    expect(feed.disabled).toBe(true);
    expect(feed.textContent).toMatch(/\d+ de ouro/);
    expect(feed.title).toMatch(/^Falta ouro: você tem 2 de \d+\.$/);
    expect(feed.querySelector('.price-shortfall__balance')!.textContent).toBe('2 de ouro');
  });

  it('takes the pet along (equip) and hides the button for the one already with you', () => {
    const { fixture, el } = open();
    (el.querySelector('.action--take') as HTMLButtonElement).click();
    const req = http.expectOne(r => r.url.endsWith('/inventory/equipment/Pet'));
    expect(req.request.body).toEqual({ itemId: 5 });
    req.flush({ items: [], equipped: [] });
    fixture.detectChanges();
    expect(el.querySelector('.action--take')).toBeNull();
  });

  it('Levar comigo tells the map which pet now follows the player', () => {
    const { fixture, el } = open();
    const changed: { asset: string | null; sad: boolean }[] = [];
    fixture.componentInstance.petChanged.subscribe(p => changed.push(p));
    (el.querySelector('.action--take') as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/inventory/equipment/Pet')).flush({ items: [], equipped: [] });
    expect(changed).toEqual([{ asset: 'porquinho', sad: true }]);
  });

  it('shows the play cooldown', () => {
    const later = new Date(Date.now() + 25 * 60_000).toISOString();
    const { el } = open([{ ...cat, canPlayAt: later }]);
    const play = el.querySelector('.action--play') as HTMLButtonElement;
    expect(play.disabled).toBe(true);
    expect(play.textContent).toContain('de novo em 25 min');
  });

  it('without pets, hides the right panel and offers the Shopping (Animais)', () => {
    const { fixture, el } = open([]);
    expect(el.querySelector('.stage')).toBeNull();
    expect(el.querySelector('.vet')!.classList.contains('vet--empty')).toBe(true);
    expect(el.querySelector('.list__empty')!.textContent).toContain('Você ainda não tem um pet');
    let opened = false;
    fixture.componentInstance.openShop.subscribe(() => (opened = true));
    (el.querySelector('.vet__shop') as HTMLButtonElement).click();
    expect(opened).toBe(true);
  });

  it('shows the nickname with the species below, and renames with the pencil', () => {
    const { fixture, el } = open([{ ...pig, nickname: 'Bacon' }]);
    expect(el.querySelector('.stage__name')!.textContent).toContain('Bacon');
    expect(el.querySelector('.stage__species')!.textContent).toContain('Torresmo');

    (el.querySelector('.stage__rename') as HTMLButtonElement).click();
    fixture.detectChanges();
    const input = el.querySelector('.pet-name__input') as HTMLInputElement;
    expect(input.value).toBe('Bacon');
    input.value = 'Linguiça';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    (el.querySelector('.pet-name__confirm') as HTMLButtonElement).click();

    const req = http.expectOne(r => r.url.endsWith('/pets/5/name'));
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ name: 'Linguiça' });
    req.flush({ ...pig, nickname: 'Linguiça' });
    fixture.detectChanges();
    expect(el.querySelector('.stage__name')!.textContent).toContain('Linguiça');
    expect(el.querySelector('app-pet-name-dialog')).toBeNull();
  });
});
