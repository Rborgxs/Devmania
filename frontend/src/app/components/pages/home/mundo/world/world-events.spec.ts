import { TestBed } from '@angular/core/testing';
import { WORLD_SESSION_PREFIX, WorldEvents } from './world-events';
import { AuthService } from '../../../../../services/auth';
import { PlayerMe } from '../../../../../core/api/api.models';

const KEY = `${WORLD_SESSION_PREFIX}u1`;

function fresh(): WorldEvents {
  TestBed.resetTestingModule();
  TestBed.inject(AuthService).setPlayer({ userId: 'u1' } as unknown as PlayerMe);
  const events = TestBed.inject(WorldEvents);
  events.restore();
  return events;
}

describe('WorldEvents', () => {
  beforeEach(() => sessionStorage.clear());

  it('saves the map and the positions in sessionStorage and restores them after a reload', () => {
    const events = fresh();
    events.savePosition('mundo', { x: 100, y: 200 });
    events.savePosition('taberna', { x: 40, y: 60 });
    expect(JSON.parse(sessionStorage.getItem(KEY)!)).toEqual({
      map: 'taberna',
      positions: { mundo: { x: 100, y: 200 }, taberna: { x: 40, y: 60 } }
    });

    const reloaded = fresh();
    expect(reloaded.map()).toBe('taberna');
    expect(reloaded.lastPosition('mundo')).toEqual({ x: 100, y: 200 });
    expect(reloaded.lastPosition('casa')).toBeNull();
  });

  it('starts in the world when the session is missing or broken', () => {
    sessionStorage.setItem(KEY, '{broken');
    expect(fresh().map()).toBe('mundo');
    sessionStorage.setItem(KEY, JSON.stringify({ map: 'taberna', positions: { taberna: { x: 'a', y: 1 } } }));
    const events = fresh();
    expect(events.map()).toBe('taberna');
    expect(events.lastPosition('taberna')).toBeNull();
  });
});
