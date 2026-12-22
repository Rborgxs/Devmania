import { Component, computed, input } from '@angular/core';

// Ícones de traço em SVG (sem emoji). Decorativos: o rótulo fica no botão (aria-label).
const PATHS: Record<string, string> = {
  back: 'M15 5l-7 7 7 7',
  'chevron-left': 'M15 5l-7 7 7 7',
  'chevron-right': 'M9 5l7 7-7 7',
  'chevron-down': 'M6 9l6 6 6-6',
  eye: 'M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z M12 9a3 3 0 1 0 0 6a3 3 0 1 0 0-6z',
  'eye-off': 'M3 3l18 18 M10.6 6.1A10 10 0 0 1 12 6c6 0 10 6 10 6a17 17 0 0 1-3.2 3.8 M6.5 6.6C3.8 8.4 2 12 2 12s4 7 10 7a9.6 9.6 0 0 0 4.4-1.1 M9.9 9.9a3 3 0 0 0 4.2 4.2',
  doc: 'M6 3h9l4 4v14H6z M15 3v4h4 M9 12h7 M9 16h7',
  folder: 'M3 6h6l2 2h10v11H3z',
  file: 'M7 3h7l4 4v14H7z M14 3v4h4',
  lock: 'M7 11h10v9H7z M9 11V8a3 3 0 0 1 6 0v3',
  flask: 'M9 3h6 M10 3v6l-5 10h14L14 9V3 M8 15h8',
  chat: 'M4 5h16v11H9l-5 4z',
  heart: 'M12 20s-7-4.4-7-10a4 4 0 0 1 7-2.6A4 4 0 0 1 19 10c0 5.6-7 10-7 10z',
  trash: 'M4 7h16 M9 7V4h6v3 M6 7l1 13h10l1-13',
  focus: 'M4 9V4h5 M15 4h5v5 M20 15v5h-5 M9 20H4v-5',
  play: 'M7 5l12 7-12 7z',
  sound: 'M4 9h4l5-4v14l-5-4H4z M16 9a4 4 0 0 1 0 6 M18.5 6.5a8 8 0 0 1 0 11',
  'sound-off': 'M4 9h4l5-4v14l-5-4H4z M16 9l6 6 M22 9l-6 6',
  timer: 'M12 8v5l3 2 M9 2h6 M12 4a9 9 0 1 0 0 18a9 9 0 1 0 0-18z',
  close: 'M6 6l12 12 M18 6L6 18',
  check: 'M5 12l5 5 9-10',
  comment: 'M4 5h16v11H9l-5 4z M8 9h8 M8 12h5',
  terminal: 'M4 6l5 5-5 5 M11 17h8',
  coin: 'M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M12 7a5 5 0 1 0 0 10a5 5 0 1 0 0-10z',
  gem: 'M6 4h12l4 5-10 11L2 9z M2 9h20 M9 4l3 5 3-5 M12 9v11',
  code: 'M8 7l-5 5 5 5 M16 7l5 5-5 5',
  users: 'M9 11a3 3 0 1 0 0-6a3 3 0 1 0 0 6z M3 20c0-3.3 2.7-6 6-6s6 2.7 6 6 M16 5.3a3 3 0 0 1 0 5.4 M17.5 14.3c2 .8 3.5 3 3.5 5.7',
  'square': 'M5 5h14v14H5z',
  'square-filled': 'M5 5h14v14H5z M8 8h8v8H8z',
  swords: 'M4 4l10 10 M4 4h4 M4 4v4 M20 4L10 14 M20 4h-4 M20 4v4 M12 16l-6 6 M12 16l6 6 M7 13l4 4 M17 13l-4 4',
  trophy: 'M7 4h10v5a5 5 0 0 1-10 0z M7 6H4v2a3 3 0 0 0 3 3 M17 6h3v2a3 3 0 0 1-3 3 M12 14v4 M8 20h8 M9 18h6',
  flag: 'M6 21V4 M6 4h11l-2 4 2 4H6',
  skip: 'M5 6l6 6-6 6 M13 6l6 6-6 6',
  spinner: 'M12 3a9 9 0 1 0 9 9',
  bits: 'M12 3l8 4.5v9L12 21l-8-4.5v-9z M12 8v8 M9 10l3-2 3 2',
  'arrow-up': 'M12 5l7 12H5z',
  'arrow-down': 'M12 19L5 7h14z',
  // HUD e topo da Home.
  key: 'M8 15a4 4 0 1 0 0-8a4 4 0 1 0 0 8z M11 11h10 M17 11v4 M20 11v3',
  map: 'M3 6l6-2 6 2 6-2v14l-6 2-6-2-6 2z M9 4v14 M15 6v14',
  shield: 'M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z',
  gear: 'M12 9a3 3 0 1 0 0 6a3 3 0 1 0 0-6z M12 2v3 M12 19v3 M2 12h3 M19 12h3 M4.9 4.9l2.1 2.1 M17 17l2.1 2.1 M4.9 19.1L7 17 M17 7l2.1-2.1',
  mail: 'M3 6h18v12H3z M3 6l9 7 9-7',
  flame: 'M12 3c1 4 5 6 5 11a5 5 0 0 1-10 0c0-3 2-4 2-7 2 1 3 3 3 5 1-2 0-6 0-9z',
  chest: 'M3 10h18v10H3z M3 10V7a3 3 0 0 1 3-3h12a3 3 0 0 1 3 3v3 M11 12h2v3h-2z',
  plus: 'M12 5v14 M5 12h14',
  search: 'M10 4a6 6 0 1 0 0 12a6 6 0 1 0 0-12z M15 15l5 5',
  home: 'M3 11l9-7 9 7 M5 9.5V20h14V9.5 M10 20v-6h4v6',
  user: 'M12 4a4 4 0 1 0 0 8a4 4 0 1 0 0-8z M4 21c0-4.4 3.6-7 8-7s8 2.6 8 7'
};

@Component({
  selector: 'app-px-icon',
  standalone: true,
  host: { 'aria-hidden': 'true', class: 'px-icon' },
  template: `
    <svg [attr.width]="size()" [attr.height]="size()" viewBox="0 0 24 24" fill="none" stroke="currentColor"
      [attr.stroke-width]="stroke()" stroke-linecap="square" stroke-linejoin="miter">
      <path [attr.d]="path()" />
    </svg>
  `,
  styles: `:host { display: inline-flex; line-height: 0; } svg { display: block; }`
})
export class PxIcon {
  readonly name = input.required<string>();
  readonly size = input(20);
  readonly stroke = input(2.2);
  readonly path = computed(() => PATHS[this.name()] ?? '');
}
