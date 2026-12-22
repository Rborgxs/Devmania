import { Component, OnInit, computed, input, output, signal } from '@angular/core';
import { PxDialog } from '../px-dialog/px-dialog';
import { SheetPreview } from '../sheet-preview/sheet-preview';

export const PET_NAME_MAX = 20;

const SUGGESTIONS = [
  'Bolinha', 'Pipoca', 'Biscoito', 'Paçoca', 'Tapioca', 'Farofa', 'Pixel', 'Byte', 'Bug', 'Lambda',
  'Cookie', 'Nuvem', 'Fumaça', 'Torresmo', 'Pudim', 'Cocada', 'Brigadeiro', 'Sushi', 'Kiwi', 'Jujuba'
];

export function randomPetName(current = '', random: () => number = Math.random): string {
  const options = SUGGESTIONS.filter(n => n !== current);
  return options[Math.floor(random() * options.length) % options.length];
}

export function validPetName(value: string): boolean {
  const name = value.trim();
  return name.length >= 1 && name.length <= PET_NAME_MAX;
}

// Pop-up para dar (ou trocar) o nome do pet: até 20 caracteres, com sugestão aleatória.
@Component({
  selector: 'app-pet-name-dialog',
  standalone: true,
  imports: [PxDialog, SheetPreview],
  template: `
    <app-px-dialog labelledBy="pet-name-title" width="min(460px, 94vw)" (closed)="closed.emit()">
      <form class="pet-name" (submit)="$event.preventDefault(); confirm()">
        <h2 id="pet-name-title" class="pet-name__title">Dê um nome ao seu {{ species() }}</h2>
        @if (sheetId(); as sheet) {
          <div class="pet-name__sprite"><app-sheet-preview [sheetId]="sheet" [height]="96" [label]="species()" /></div>
        }
        <label class="pet-name__label" for="pet-name-input">Nome (até {{ max }} caracteres)</label>
        <div class="pet-name__row">
          <input id="pet-name-input" class="pet-name__input" type="text" autocomplete="off" [attr.maxlength]="max"
            [value]="name()" (input)="name.set($any($event.target).value)" />
          <button type="button" class="px-btn pet-name__dice" title="Sortear outro nome" aria-label="Sortear outro nome"
            (click)="shuffle()">🎲</button>
        </div>
        <p class="pet-name__count" [class.pet-name__count--bad]="!valid()">{{ name().trim().length }}/{{ max }}</p>
        <div class="pet-name__actions">
          <button type="button" class="px-btn" (click)="closed.emit()">Cancelar</button>
          <button type="submit" class="px-btn px-btn--green pet-name__confirm" [disabled]="!valid() || busy()">Confirmar</button>
        </div>
      </form>
    </app-px-dialog>
  `,
  styles: `
    .pet-name { display: grid; gap: 10px; padding: 26px 28px 22px; color: var(--px-text, #f6e7c1); }
    .pet-name__title { margin: 0 40px 4px 0; font-family: var(--font-title); font-size: clamp(1.4rem, 3dvh, 1.9rem); }
    .pet-name__sprite { display: grid; place-items: center; min-height: 96px; }
    .pet-name__label { font-family: var(--font-ui); font-size: 1rem; }
    .pet-name__row { display: flex; gap: 8px; }
    .pet-name__input {
      flex: 1; min-width: 0; padding: 8px 10px; font-family: var(--font-ui); font-size: 1.15rem;
      color: var(--px-parchment-text); background: var(--px-parchment); border: 3px solid var(--px-wood-border);
    }
    .pet-name__input:focus-visible { outline: 3px solid var(--px-gold); outline-offset: 1px; }
    .pet-name__dice { min-width: 48px; font-size: 1.2rem; }
    .pet-name__count { margin: 0; font-family: var(--font-num); font-size: 1rem; text-align: right; opacity: 0.8; }
    .pet-name__count--bad { color: #ff9b8a; opacity: 1; }
    .pet-name__actions { display: flex; justify-content: flex-end; gap: 10px; }
  `
})
export class PetNameDialog implements OnInit {
  readonly species = input.required<string>();
  readonly sheetId = input<string | null>(null);
  readonly initial = input<string | null>(null);
  readonly busy = input(false);
  readonly confirmed = output<string>();
  readonly closed = output<void>();

  readonly max = PET_NAME_MAX;
  readonly name = signal('');
  readonly valid = computed(() => validPetName(this.name()));

  ngOnInit(): void {
    this.name.set(this.initial() ?? randomPetName());
  }

  shuffle(): void {
    this.name.set(randomPetName(this.name()));
  }

  confirm(): void {
    if (this.valid() && !this.busy()) this.confirmed.emit(this.name().trim());
  }
}
