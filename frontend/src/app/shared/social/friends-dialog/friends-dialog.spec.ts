import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { FriendsDialog } from './friends-dialog';

@Component({
  standalone: true,
  imports: [FriendsDialog],
  template: `
    <button type="button" class="opener" (click)="open.set(true)">Convidar amigos</button>
    @if (open()) { <app-friends-dialog (closed)="open.set(false)" /> }
  `
})
class Host {
  readonly open = signal(false);
}

describe('FriendsDialog', () => {
  it('opens the wide friends panel, Esc closes it and the focus returns to the opener', async () => {
    TestBed.configureTestingModule({ imports: [Host] });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    document.body.appendChild(el);
    const opener = el.querySelector('.opener') as HTMLButtonElement;
    opener.focus();
    opener.click();
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne(r => r.url.endsWith('/friends')).flush({ friends: [], incoming: [], outgoing: [] });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('.friends--wide')).not.toBeNull();
    expect(el.querySelector('[role="dialog"]')?.getAttribute('aria-labelledby')).toBe('friends-title');

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    await fixture.whenStable();
    expect(fixture.componentInstance.open()).toBe(false);
    expect(el.querySelector('app-friends-dialog')).toBeNull();
    expect(document.activeElement).toBe(opener);
    el.remove();
  });
});
