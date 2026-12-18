import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { Veterinario } from './veterinario';
import { WalletService } from '../../../../services/wallet';
import { PetDto } from '../../../../core/api/world.models';

const frog: PetDto = {
  itemId: 19, name: 'Sapo Compilador', rarity: 'Common', assetUrl: null, hunger: 60, happiness: 90, sad: false, equipped: true, canPlayAt: null
};

describe('Veterinario', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [Veterinario],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    });
  });

  it('lists the pets and feeds one, updating the wallet', () => {
    const fixture = TestBed.createComponent(Veterinario);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne(r => r.url.endsWith('/pets')).flush([frog]);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Sapo Compilador');

    fixture.componentInstance.care(frog, 'Feed');
    const request = http.expectOne(r => r.url.endsWith('/pets/19/care'));
    expect(request.request.body).toEqual({ action: 'Feed' });
    request.flush({ pet: { ...frog, hunger: 100 }, wallet: { gold: 45, jewels: 2 } });

    expect(fixture.componentInstance.pets()![0].hunger).toBe(100);
    expect(TestBed.inject(WalletService).coins()).toBe(45);
  });

  it('waits an hour between plays', () => {
    const fixture = TestBed.createComponent(Veterinario);
    const later = new Date(Date.now() + 30 * 60_000).toISOString();
    expect(fixture.componentInstance.canPlay({ ...frog, canPlayAt: later })).toBe(false);
    expect(fixture.componentInstance.playLabel({ ...frog, canPlayAt: later })).toBe('Brincar (em 30 min)');
    expect(fixture.componentInstance.canPlay(frog)).toBe(true);
  });

  it('points to the Workshop when there are no pets', () => {
    const fixture = TestBed.createComponent(Veterinario);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne(r => r.url.endsWith('/pets')).flush([]);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Comprar na Oficina');
  });
});
