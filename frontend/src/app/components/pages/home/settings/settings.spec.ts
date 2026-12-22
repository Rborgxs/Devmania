import { TestBed } from '@angular/core/testing';
import { HttpTestingController } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { vi } from 'vitest';
import { Settings, TEXT_DEBOUNCE_MS } from './settings';
import { AuthService } from '../../../../services/auth';
import { PlayerMe } from '../../../../core/api/api.models';

const ME = {
  userId: 'u1', userName: 'ByteCavaleiro', email: 'byte@exemplo.com', displayName: 'Byte', bio: null, preferredLanguage: 'JavaScript',
  master: { id: 3, name: 'Aldric', title: 'o Arquimago', description: '', imageUrl: 'assets/characters/aldric_default.png', traits: [] },
  gold: 0, jewels: 0, league: { league: 'Safira', division: 3, placementDone: true, ratingVisible: true, unlockedModes: ['Fit'], canJoinTournaments: true },
  ratings: { fit: 0, fix: 0, style: 0, overall: 0 }, streak: null, unreadInbox: 0, skin: 'cavaleiro-1'
} as unknown as PlayerMe;

describe('Settings', () => {
  let http: HttpTestingController;

  async function open(url = '/configuracoes') {
    TestBed.configureTestingModule({ providers: [provideRouter([{ path: 'configuracoes', component: Settings }])] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).setPlayer(ME);
    const harness = await RouterTestingHarness.create(url);
    http.match(r => r.url.endsWith('/players/me/settings')).forEach(r => r.flush({ mentorTips: true, invites: true, events: true, petCare: true }));
    harness.detectChanges();
    return { harness, el: harness.routeNativeElement as HTMLElement };
  }

  it('opens the section from the URL and marks it as the current page', async () => {
    const { harness, el } = await open('/configuracoes?secao=jogo');
    expect(el.querySelector('#section-title')!.textContent!.trim()).toBe('Jogo');
    expect(el.querySelector('[aria-current="page"]')!.textContent).toContain('Jogo');
    expect(el.textContent).toContain('Aldric, o Arquimago');

    await harness.navigateByUrl('/configuracoes?secao=sessao');
    harness.detectChanges();
    expect(el.querySelector('#section-title')!.textContent!.trim()).toBe('Sessão');
  });

  it('saves the display name once typing stops (debounce) and shows "Salvo"', async () => {
    vi.useFakeTimers();
    try {
      const { harness, el } = await open();
      const input = el.querySelector('#display-name') as HTMLInputElement;
      for (const value of ['Byte C', 'Byte Ca', 'Byte Cavaleiro']) {
        input.value = value;
        input.dispatchEvent(new Event('input'));
        vi.advanceTimersByTime(200);
      }
      http.expectNone(r => r.url.endsWith('/players/me') && r.method === 'PUT');

      vi.advanceTimersByTime(TEXT_DEBOUNCE_MS);
      const req = http.expectOne(r => r.url.endsWith('/players/me') && r.method === 'PUT');
      expect(req.request.body).toEqual({ displayName: 'Byte Cavaleiro' });
      req.flush({ ...ME, displayName: 'Byte Cavaleiro' });
      harness.detectChanges();
      expect(el.querySelector('.status[data-state="saved"]')!.textContent).toContain('Salvo');
    } finally {
      vi.useRealTimers();
    }
  });

  it('shows the API error next to the row', async () => {
    const { harness, el } = await open('/configuracoes?secao=jogo');
    (el.querySelectorAll('.segmented__item')[1] as HTMLButtonElement).click();
    http.expectOne(r => r.url.endsWith('/players/me') && r.method === 'PUT')
      .flush({ title: 'Linguagem indisponível', detail: 'Python só com o Piston.' }, { status: 400, statusText: 'Bad Request' });
    harness.detectChanges();
    const status = el.querySelector('.status[data-state="error"]')!;
    expect(status.getAttribute('role')).toBe('alert');
    expect(status.textContent!.trim().length).toBeGreaterThan(0);
  });

  it('saves a notification switch on the server', async () => {
    const { harness, el } = await open('/configuracoes?secao=notificacoes');
    const sw = el.querySelectorAll<HTMLButtonElement>('[role="switch"]')[3];
    sw.click();
    const req = http.expectOne(r => r.url.endsWith('/players/me/settings') && r.method === 'PUT');
    expect(req.request.body).toEqual({ petCare: false });
    req.flush({ mentorTips: true, invites: true, events: true, petCare: false });
    harness.detectChanges();
    expect(sw.getAttribute('aria-checked')).toBe('false');
  });

  it('only enables "Excluir para sempre" with the right user name', async () => {
    const { harness, el } = await open('/configuracoes?secao=sessao');
    (el.querySelector('.danger__btn') as HTMLButtonElement).click();
    harness.detectChanges();
    const root = harness.fixture.nativeElement as HTMLElement;
    const input = root.querySelector('app-delete-dialog input') as HTMLInputElement;
    const confirm = () => root.querySelector('app-delete-dialog .danger') as HTMLButtonElement;
    expect(confirm().disabled).toBe(true);

    input.value = 'bytecavaleir';
    input.dispatchEvent(new Event('input'));
    harness.detectChanges();
    expect(confirm().disabled).toBe(true);

    input.value = '@bytecavaleiro';
    input.dispatchEvent(new Event('input'));
    harness.detectChanges();
    expect(confirm().disabled).toBe(false);
  });
});
