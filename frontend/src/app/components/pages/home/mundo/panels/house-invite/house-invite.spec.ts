import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { HouseInvite } from './house-invite';

describe('HouseInvite', () => {
  it('lists friends and sends the visit invite', () => {
    const fixture = TestBed.createComponent(HouseInvite);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/v1/friends').flush({
      friends: [{ friendshipId: 'f1', userId: 'u2', displayName: 'Lancelot', avatarUrl: null, status: 'Accepted', incoming: false, since: '' }],
      incoming: [],
      outgoing: []
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Lancelot');

    (fixture.nativeElement.querySelector('.invite__button') as HTMLButtonElement).click();
    const request = http.expectOne('/api/v1/house/invites');
    expect(request.request.body).toEqual({ friendId: 'u2' });
    request.flush(null, { status: 204, statusText: 'No Content' });
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Lancelot recebeu o convite.');
    expect(fixture.nativeElement.querySelector('.invite__button').textContent).toContain('Convidado');
    http.verify();
  });
});
