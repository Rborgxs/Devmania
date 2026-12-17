import { blockedShortcut, guardClipboard } from './clipboard-guard';

describe('guardClipboard', () => {
  let host: HTMLDivElement;
  let inner: HTMLTextAreaElement;
  let blocked: string[];
  let release: () => void;

  beforeEach(() => {
    host = document.createElement('div');
    inner = document.createElement('textarea');
    host.appendChild(inner);
    document.body.appendChild(host);
    blocked = [];
    release = guardClipboard(host, action => blocked.push(action));
  });

  afterEach(() => {
    release();
    host.remove();
  });

  function fire(type: string, init: EventInit = {}): Event {
    const event = new Event(type, { bubbles: true, cancelable: true, ...init });
    inner.dispatchEvent(event);
    return event;
  }

  it.each(['copy', 'cut', 'paste', 'drop', 'contextmenu'])('bloqueia %s no elemento interno', type => {
    const event = fire(type);
    expect(event.defaultPrevented).toBe(true);
    expect(blocked).toHaveLength(1);
  });

  it('bloqueia Ctrl+V e Shift+Insert, mas deixa digitar', () => {
    const paste = new KeyboardEvent('keydown', { key: 'v', ctrlKey: true, bubbles: true, cancelable: true });
    const shiftInsert = new KeyboardEvent('keydown', { key: 'Insert', shiftKey: true, bubbles: true, cancelable: true });
    const typing = new KeyboardEvent('keydown', { key: 'v', bubbles: true, cancelable: true });

    inner.dispatchEvent(paste);
    inner.dispatchEvent(shiftInsert);
    inner.dispatchEvent(typing);

    expect(paste.defaultPrevented).toBe(true);
    expect(shiftInsert.defaultPrevented).toBe(true);
    expect(typing.defaultPrevented).toBe(false);
  });

  it('o handler interno não recebe o paste (captura no elemento de fora)', () => {
    const inside = vi.fn();
    inner.addEventListener('paste', inside);
    fire('paste');
    expect(inside).not.toHaveBeenCalled();
  });

  it('depois de liberar, nada é bloqueado', () => {
    release();
    expect(fire('paste').defaultPrevented).toBe(false);
  });
});

describe('blockedShortcut', () => {
  it('reconhece copiar, recortar e colar com Ctrl ou Cmd', () => {
    expect(blockedShortcut(new KeyboardEvent('keydown', { key: 'c', metaKey: true }))).toBe('copy');
    expect(blockedShortcut(new KeyboardEvent('keydown', { key: 'X', ctrlKey: true }))).toBe('cut');
    expect(blockedShortcut(new KeyboardEvent('keydown', { key: 'Insert', ctrlKey: true }))).toBe('copy');
    expect(blockedShortcut(new KeyboardEvent('keydown', { key: 'a', ctrlKey: true }))).toBeNull();
  });
});
