import { PetDto } from '../../../../core/api/world.models';
import { humor, mood, petSpeech, playCooldownMinutes, species } from './veterinario.logic';

function pet(extra: Partial<PetDto> = {}): PetDto {
  return { itemId: 1, name: 'Torresmo', nickname: null, rarity: 'Uncommon', assetUrl: 'porquinho', hunger: 80, happiness: 90, sad: false, equipped: false, canPlayAt: null, ...extra };
}

describe('veterinario.logic', () => {
  it('uses the lowest of hunger and happiness as humor, with Feliz / Bem / Triste', () => {
    expect(humor(pet({ hunger: 22, happiness: 70 }))).toBe(22);
    expect(mood(pet())).toBe('Feliz');
    expect(mood(pet({ hunger: 45 }))).toBe('Bem');
    expect(mood(pet({ hunger: 22, sad: true }))).toBe('Triste');
  });

  it('names the species and speaks by mood', () => {
    expect(species(pet())).toBe('Porco');
    expect(petSpeech(pet({ hunger: 22, sad: true }))).toBe('Oinc... tô com fome.');
    expect(petSpeech(pet({ happiness: 10, hunger: 50, sad: true }))).toBe('Oinc... quero brincar.');
  });

  it('counts the play cooldown in minutes', () => {
    const now = Date.parse('2026-12-22T12:00:00Z');
    expect(playCooldownMinutes(pet({ canPlayAt: '2026-12-22T12:25:10Z' }), now)).toBe(26);
    expect(playCooldownMinutes(pet({ canPlayAt: '2026-12-22T11:00:00Z' }), now)).toBeNull();
    expect(playCooldownMinutes(pet(), now)).toBeNull();
  });
});
