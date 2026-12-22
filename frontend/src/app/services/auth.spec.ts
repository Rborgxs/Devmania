import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Router, provideRouter } from '@angular/router';

import { AuthService } from './auth';
import { WalletService } from './wallet';
import { authInterceptor } from '../core/auth/auth.interceptor';
import { AuthResponse, PlayerMe } from '../core/api/api.models';

const player: PlayerMe = {
  userId: '1b4e28ba-2fa1-11d2-883f-0016d3cca427',
  userName: 'arthur',
  email: 'arthur@exemplo.com',
  displayName: 'Arthur',
  bio: null,
  preferredLanguage: 'JavaScript',
  master: null,
  gold: 50,
  jewels: 0,
  league: { league: null, division: null, placementDone: false, ratingVisible: false, unlockedModes: [], canJoinTournaments: false },
  ratings: { fit: null, fix: null, style: null, overall: null },
  streak: null,
  unreadInbox: 0, skin: 'cavaleiro-1'
};

function authResponse(hoursValid = 8): AuthResponse {
  return {
    accessToken: 'token-de-teste',
    expiresAt: new Date(Date.now() + hoursValid * 3_600_000).toISOString(),
    player
  };
}

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        // O interceptor manda para /login quando a API responde 401.
        provideRouter([{ path: 'login', children: [] }])
      ]
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('starts logged out', () => {
    expect(service.isAuthenticated()).toBe(false);
    expect(service.token()).toBeNull();
  });

  it('login stores the token, the player and the gold balance', () => {
    service.login('arthur', 'excalibur1').subscribe();

    const request = http.expectOne('/api/v1/auth/login');
    expect(request.request.body).toEqual({ login: 'arthur', password: 'excalibur1' });
    request.flush(authResponse());

    expect(service.isAuthenticated()).toBe(true);
    expect(service.player()?.userName).toBe('arthur');
    expect(TestBed.inject(WalletService).coins()).toBe(50);
    expect(localStorage.getItem('devmania.session')).toContain('token-de-teste');
  });

  it('sends the token on API calls', () => {
    service.login('arthur', 'excalibur1').subscribe();
    http.expectOne('/api/v1/auth/login').flush(authResponse());

    TestBed.inject(HttpClient).get('/api/v1/players/me').subscribe();
    const request = http.expectOne('/api/v1/players/me');
    expect(request.request.headers.get('Authorization')).toBe('Bearer token-de-teste');
    request.flush(player);
  });

  it('does not send the token to other hosts', () => {
    service.login('arthur', 'excalibur1').subscribe();
    http.expectOne('/api/v1/auth/login').flush(authResponse());

    TestBed.inject(HttpClient).get('https://exemplo.com/dados').subscribe();
    const request = http.expectOne('https://exemplo.com/dados');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });

  it('a 401 from the API ends the session and goes to login', async () => {
    service.login('arthur', 'excalibur1').subscribe();
    http.expectOne('/api/v1/auth/login').flush(authResponse());

    TestBed.inject(HttpClient).get('/api/v1/players/me').subscribe({ error: () => undefined });
    http.expectOne('/api/v1/players/me').flush({}, { status: 401, statusText: 'Unauthorized' });
    await new Promise(resolve => setTimeout(resolve)); // deixa a navegação terminar

    expect(service.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('devmania.session')).toBeNull();
    expect(TestBed.inject(Router).url).toBe('/login');
  });

  it('logout clears the session and the balance', () => {
    service.login('arthur', 'excalibur1').subscribe();
    http.expectOne('/api/v1/auth/login').flush(authResponse());

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.player()).toBeNull();
    expect(TestBed.inject(WalletService).coins()).toBe(0);
  });

  it('whenPlayer shares one /me for every caller after a reload', async () => {
    localStorage.setItem('devmania.session', JSON.stringify({ token: 't', expiresAt: new Date(Date.now() + 3_600_000).toISOString() }));
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting(), provideRouter([{ path: 'login', children: [] }])]
    });
    const fresh = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
    const a = fresh.whenPlayer();
    const b = fresh.whenPlayer();
    http.expectOne('/api/v1/players/me').flush(player);
    expect((await a)?.userName).toBe('arthur');
    expect((await b)?.userName).toBe('arthur');
    expect(await fresh.whenPlayer()).toBe(fresh.player());
  });

  it('whenPlayer is null without a session', async () => {
    expect(await service.whenPlayer()).toBeNull();
  });
});
