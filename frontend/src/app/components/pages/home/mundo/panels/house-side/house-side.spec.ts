import { TestBed } from '@angular/core/testing';
import { HouseSide, HouseResident } from './house-side';

const RESIDENTS: HouseResident[] = [
  { userId: 'u2', name: 'NoiteDev', skin: null, joinedAt: new Date(2026, 11, 22, 9, 12).toISOString() },
  { userId: 'u1', name: 'Arthur', skin: null, joinedAt: new Date(2026, 11, 22, 8, 0).toISOString() }
];

describe('HouseSide', () => {
  function open(isOwner: boolean) {
    TestBed.configureTestingModule({ imports: [HouseSide] });
    const fixture = TestBed.createComponent(HouseSide);
    fixture.componentRef.setInput('ownerId', 'u1');
    fixture.componentRef.setInput('ownerName', 'Arthur');
    fixture.componentRef.setInput('isOwner', isOwner);
    fixture.componentRef.setInput('residents', RESIDENTS);
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('lists the owner first with the DONO badge, then who arrived and when', () => {
    const { el } = open(true);
    expect(el.querySelector('.side__title')!.textContent).toContain('Sua casa');
    expect(el.querySelector('.box__head')!.textContent).toContain('Na casa · 2');
    const rows = Array.from(el.querySelectorAll('.resident'));
    expect(rows[0].classList).toContain('resident--owner');
    expect(rows[0].querySelector('.resident__badge')!.textContent).toBe('Dono');
    expect(rows[1].querySelector('.resident__name')!.textContent).toContain('NoiteDev');
    expect(rows[1].querySelector('.resident__meta')!.textContent).toBe('chegou às 09:12');
  });

  it('shows "Convidar amigos" only to the owner and emits leave and invite', () => {
    const { fixture, el } = open(true);
    const events: string[] = [];
    fixture.componentInstance.leave.subscribe(() => events.push('leave'));
    fixture.componentInstance.invite.subscribe(() => events.push('invite'));
    (el.querySelector('.side__invite') as HTMLButtonElement).click();
    (el.querySelector('.side__leave') as HTMLButtonElement).click();
    expect(events).toEqual(['invite', 'leave']);
  });

  it('a visitor sees "Casa de X" and no invite button', () => {
    const { el } = open(false);
    expect(el.querySelector('.side__title')!.textContent).toContain('Casa de Arthur');
    expect(el.querySelector('.side__invite')).toBeNull();
  });

  it('no longer shows the "em breve" decoration note', () => {
    const { el } = open(true);
    expect(el.textContent).not.toContain('em breve');
    expect(el.querySelector('.side__soon')).toBeNull();
  });
});
