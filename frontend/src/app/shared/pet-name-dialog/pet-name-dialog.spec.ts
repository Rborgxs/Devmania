import { TestBed } from '@angular/core/testing';
import { PetNameDialog, randomPetName, validPetName } from './pet-name-dialog';

describe('PetNameDialog', () => {
  it('accepts 1 to 20 characters after trimming', () => {
    expect(validPetName('A')).toBe(true);
    expect(validPetName('  Bolinha  ')).toBe(true);
    expect(validPetName('x'.repeat(20))).toBe(true);
    expect(validPetName('')).toBe(false);
    expect(validPetName('   ')).toBe(false);
    expect(validPetName('x'.repeat(21))).toBe(false);
  });

  it('suggests a different random name', () => {
    expect(randomPetName('Bolinha', () => 0)).not.toBe('Bolinha');
    expect(validPetName(randomPetName())).toBe(true);
  });

  it('starts with a suggestion and only confirms a valid name', () => {
    TestBed.configureTestingModule({ imports: [PetNameDialog] });
    const fixture = TestBed.createComponent(PetNameDialog);
    fixture.componentRef.setInput('species', 'Ovelha');
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const confirmed: string[] = [];
    fixture.componentInstance.confirmed.subscribe(n => confirmed.push(n));

    expect(el.querySelector('.pet-name__title')!.textContent).toContain('Dê um nome ao seu Ovelha');
    const input = el.querySelector('.pet-name__input') as HTMLInputElement;
    const confirm = el.querySelector('.pet-name__confirm') as HTMLButtonElement;
    expect(input.value.length).toBeGreaterThan(0);
    expect(input.getAttribute('maxlength')).toBe('20');

    input.value = '';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(confirm.disabled).toBe(true);

    input.value = ' Nuvem ';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    confirm.click();
    expect(confirmed).toEqual(['Nuvem']);
  });
});
