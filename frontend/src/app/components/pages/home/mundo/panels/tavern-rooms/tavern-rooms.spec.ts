import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { TavernRooms } from './tavern-rooms';

describe('TavernRooms', () => {
  function open(current = 'javascript') {
    TestBed.configureTestingModule({ imports: [TavernRooms] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(TavernRooms);
    fixture.componentRef.setInput('current', current);
    fixture.detectChanges();
    http.expectOne(r => r.url.endsWith('/friends')).flush({
      friends: [
        { friendshipId: 'f1', userId: 'u2', displayName: 'NoiteDev', avatarUrl: null, status: 'Accepted', incoming: false, since: '2026-12-01', where: 'Na Taberna · JavaScript' },
        { friendshipId: 'f2', userId: 'u3', displayName: 'Grunt.js', avatarUrl: null, status: 'Accepted', incoming: false, since: '2026-12-01', where: 'Na Taberna · Papo livre' },
        { friendshipId: 'f3', userId: 'u4', displayName: 'Longe', avatarUrl: null, status: 'Accepted', incoming: false, since: '2026-12-01', where: null }
      ],
      incoming: [], outgoing: []
    });
    http.expectOne(r => r.url.endsWith('/tavern/rooms')).flush([
      { id: 'javascript', name: 'JavaScript', players: 12 },
      { id: 'papo', name: 'Papo livre', players: 21 }
    ]);
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('lists the tables with icon, summary and players, marking the current one', () => {
    const { el } = open();
    const rooms = Array.from(el.querySelectorAll('.room'));
    expect(rooms[0].textContent).toContain('JavaScript');
    expect(rooms[0].textContent).toContain('■ 12');
    expect(rooms[0].getAttribute('aria-checked')).toBe('true');
    expect(rooms[1].querySelector('.mug')).not.toBeNull();
  });

  it('shows friends in the tavern: "aqui" for this table, "em <sala>" for the others', () => {
    const { el } = open();
    const friends = Array.from(el.querySelectorAll('.friend')).map(f =>
      `${f.querySelector('.friend__name')!.textContent!.trim()} ${f.querySelector('.friend__where')!.textContent!.trim()}`);
    expect(friends).toEqual(['NoiteDev aqui', 'Grunt.js em Papo livre']);
  });

  it('emits the chosen table and the leave', () => {
    const { fixture, el } = open();
    const chosen: string[] = [];
    let left = false;
    fixture.componentInstance.choose.subscribe(id => chosen.push(id));
    fixture.componentInstance.leave.subscribe(() => (left = true));
    (el.querySelectorAll('.room')[1] as HTMLButtonElement).click();
    (el.querySelector('.rooms__leave') as HTMLButtonElement).click();
    expect(chosen).toEqual(['papo']);
    expect(left).toBe(true);
  });
});
