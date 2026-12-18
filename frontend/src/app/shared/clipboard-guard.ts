export function guardClipboard(element: HTMLElement, onBlocked?: (action: BlockedAction) => void): () => void {
  const block = (action: BlockedAction) => (event: Event) => {
    event.preventDefault();
    event.stopPropagation();
    onBlocked?.(action);
  };

  const listeners: [string, EventListener][] = [
    ['copy', block('copy')],
    ['cut', block('cut')],
    ['paste', block('paste')],
    ['drop', block('drop')],
    ['dragstart', block('drop')],
    ['contextmenu', block('menu')],
    [
      'beforeinput',
      (event: Event) => {
        const type = (event as InputEvent).inputType;
        if (type === 'insertFromPaste' || type === 'insertFromDrop' || type === 'insertFromPasteAsQuotation') {
          block('paste')(event);
        }
      }
    ],
    [
      'keydown',
      (event: Event) => {
        const action = blockedShortcut(event as KeyboardEvent);
        if (action) {
          block(action)(event);
        }
      }
    ]
  ];

  for (const [type, listener] of listeners) {
    element.addEventListener(type, listener, { capture: true });
  }

  return () => {
    for (const [type, listener] of listeners) {
      element.removeEventListener(type, listener, { capture: true });
    }
  };
}

export type BlockedAction = 'copy' | 'cut' | 'paste' | 'drop' | 'menu';

export function blockedShortcut(event: KeyboardEvent): BlockedAction | null {
  const key = event.key.toLowerCase();
  const mod = event.ctrlKey || event.metaKey;

  if (mod && !event.altKey && key === 'c') return 'copy';
  if (mod && !event.altKey && key === 'x') return 'cut';
  if (mod && !event.altKey && key === 'v') return 'paste';
  if (event.shiftKey && key === 'insert') return 'paste';
  if (mod && key === 'insert') return 'copy';
  return null;
}

export const BLOCKED_MESSAGE = 'Copiar e colar estão bloqueados durante o duelo.';
