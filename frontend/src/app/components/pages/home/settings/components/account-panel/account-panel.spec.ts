import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { AccountPanel } from './account-panel';
import { AuthService } from '../../../../../../services/auth';
import { PlayerMe } from '../../../../../../core/api/api.models';

const player: PlayerMe = {
  userId: '1', userName: 'arthur', email: 'arthur@exemplo.com', displayName: 'Arthur', bio: null,
  preferredLanguage: 'JavaScript', master: null, gold: 50, jewels: 0,
  league: { league: null, division: null, placementDone: false, ratingVisible: false, unlockedModes: [], canJoinTournaments: false },
  ratings: { fit: null, fix: null, style: null, overall: null }, streak: null, unreadInbox: 0, skin: 'cavaleiro-1'
};

describe('AccountPanel', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AccountPanel],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    });
    TestBed.inject(AuthService).setPlayer(player);
    http = TestBed.inject(HttpTestingController);
  });

  it('saves only what changed and keeps the new profile', () => {
    const fixture = TestBed.createComponent(AccountPanel);
    fixture.detectChanges();
    http.expectOne('/api/v1/masters').flush([]);

    const panel = fixture.componentInstance;
    expect(panel.dirty()).toBe(false);

    panel.displayName.set('Rei Arthur');
    expect(panel.dirty()).toBe(true);
    panel.save();

    const request = http.expectOne('/api/v1/players/me');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ displayName: 'Rei Arthur', bio: '', preferredLanguage: 'JavaScript' });
    request.flush({ ...player, displayName: 'Rei Arthur' });

    expect(TestBed.inject(AuthService).player()?.displayName).toBe('Rei Arthur');
    expect(panel.dirty()).toBe(false);
    http.verify();
  });
});
