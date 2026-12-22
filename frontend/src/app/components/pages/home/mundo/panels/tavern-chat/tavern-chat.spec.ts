import { TestBed } from '@angular/core/testing';
import { TavernChat, TavernFeedItem } from './tavern-chat';

const FEED: TavernFeedItem[] = [
  { kind: 'notice', id: 'n1', text: 'NoiteDev entrou na casa' },
  { kind: 'line', id: 'l1', line: { id: 1, channel: 'casa:u1', userId: 'u2', displayName: 'NoiteDev', text: 'cheguei!', createdAt: '2026-12-22T12:00:00Z' } }
];

describe('TavernChat', () => {
  function open(house: boolean) {
    TestBed.configureTestingModule({ imports: [TavernChat] });
    const fixture = TestBed.createComponent(TavernChat);
    fixture.componentRef.setInput('feed', FEED);
    fixture.componentRef.setInput('table', house ? 'casa' : 'Papo livre');
    if (house) {
      fixture.componentRef.setInput('heading', 'Conversa da casa');
      fixture.componentRef.setInput('placeholder', 'Fale com quem está na casa...');
      fixture.componentRef.setInput('inputLabel', 'Mensagem para quem está na casa');
    }
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('in the house, uses the house heading and placeholder, shows the join notice and limits to 200', () => {
    const { el } = open(true);
    expect(el.querySelector('.chat__title')!.textContent).toBe('Conversa da casa');
    const input = el.querySelector('.chat__input') as HTMLInputElement;
    expect(input.placeholder).toBe('Fale com quem está na casa...');
    expect(input.getAttribute('aria-label')).toBe('Mensagem para quem está na casa');
    expect(input.getAttribute('maxlength')).toBe('200');
    expect(Array.from(el.querySelectorAll('.chat__notice')).map(n => n.textContent)).toContain('— NoiteDev entrou na casa —');
    expect(el.textContent).toContain('cheguei!');
  });

  it('keeps the table texts in the tavern', () => {
    const { el } = open(false);
    expect(el.querySelector('.chat__title')!.textContent).toBe('Chat da mesa');
    expect((el.querySelector('.chat__input') as HTMLInputElement).placeholder).toBe('Fale com a mesa do Papo livre...');
  });

  it('sends the trimmed text cut at 200 and clears the field', () => {
    const { fixture, el } = open(true);
    const sent: string[] = [];
    fixture.componentInstance.send.subscribe(t => sent.push(t));
    fixture.componentInstance.draft.set('  ' + 'a'.repeat(250) + '  ');
    (el.querySelector('.chat__form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    expect(sent).toEqual(['a'.repeat(200)]);
    expect(fixture.componentInstance.draft()).toBe('');
  });
});
