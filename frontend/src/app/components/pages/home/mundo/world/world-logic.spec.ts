import { animationFrames, directionOf, distanceTo, doorTarget, facesLeft, gridToScreen, inside, keysToGrid, nearestDoor, tiledToGrid } from './world-logic';

const none = { up: false, down: false, left: false, right: false };

describe('world-logic', () => {
  it('maps screen keys to the isometric grid', () => {
    const down = keysToGrid({ ...none, down: true });
    expect(down.x).toBeCloseTo(Math.SQRT1_2);
    expect(down.y).toBeCloseTo(Math.SQRT1_2);
    const right = keysToGrid({ ...none, right: true });
    expect(right.x).toBeCloseTo(Math.SQRT1_2);
    expect(right.y).toBeCloseTo(-Math.SQRT1_2);
    expect(keysToGrid(none)).toEqual({ x: 0, y: 0 });
    // Baixo + direita = só +x na grade (SE na tela).
    const diagonal = keysToGrid({ ...none, down: true, right: true });
    expect(diagonal.x).toBeCloseTo(1);
    expect(diagonal.y).toBeCloseTo(0);
  });

  it('picks the animation direction', () => {
    expect(directionOf({ x: 1, y: 0 }, 'NW')).toBe('SE');
    expect(directionOf({ x: 0, y: 1 }, 'NW')).toBe('SW');
    expect(directionOf({ x: -1, y: 0 }, 'SE')).toBe('NW');
    expect(directionOf({ x: 0, y: -1 }, 'SE')).toBe('NE');
    expect(directionOf({ x: -1, y: -1 }, 'SE')).toBe('NE');
    expect(directionOf({ x: 0, y: 0 }, 'SW')).toBe('SW');
  });

  it('projects the grid like Phaser draws isometric tiles', () => {
    // Centro do tile (0,0): meia largura para a direita, meia altura para baixo.
    expect(gridToScreen({ x: 0.5, y: 0.5 })).toEqual({ x: 32, y: 16 });
    expect(gridToScreen({ x: 1.5, y: 0.5 }, { x: 100, y: 0 })).toEqual({ x: 164, y: 32 });
    expect(tiledToGrid(64, 96)).toEqual({ x: 2, y: 3 });
  });

  it('uses rows 0-3 for idle and 4-7 for walking', () => {
    expect(animationFrames('SE', false)).toEqual([0, 1, 2, 3]);
    expect(animationFrames('NW', false)).toEqual([24, 25, 26, 27]);
    expect(animationFrames('SW', true)).toEqual([40, 41, 42, 43, 44, 45, 46, 47]);
  });

  it('knows where each door goes', () => {
    expect(doorTarget('oficina')).toEqual({ kind: 'route', path: '/oficina' });
    expect(doorTarget('veterinario')).toEqual({ kind: 'route', path: '/veterinario' });
    expect(doorTarget('academia')).toEqual({ kind: 'soon', label: 'Academia' });
    expect(doorTarget('taberna')).toEqual({ kind: 'scene', scene: 'Tavern' });
    expect(doorTarget('mundo')).toEqual({ kind: 'scene', scene: 'World' });
    expect(doorTarget('casa')).toEqual({ kind: 'soon', label: 'Casa' });
    expect(doorTarget('nada')).toBeNull();
  });

  it('checks door rectangles', () => {
    expect(inside({ x: 2.5, y: 3 }, { x: 2, y: 3, width: 2, height: 1 })).toBe(true);
    expect(inside({ x: 4, y: 3 }, { x: 2, y: 3, width: 2, height: 1 })).toBe(false);
    expect(distanceTo({ x: 3, y: 3.5 }, { x: 2, y: 3, width: 2, height: 1 })).toBe(0);
    expect(distanceTo({ x: 3, y: 5 }, { x: 2, y: 3, width: 2, height: 1 })).toBe(1);
  });

  it('offers the nearest door within one tile', () => {
    const oficina = { x: 2, y: 3, width: 2, height: 1, destino: 'oficina' };
    const taberna = { x: 6, y: 3, width: 2, height: 1, destino: 'taberna' };
    expect(nearestDoor({ x: 3, y: 4.8 }, [oficina, taberna])?.destino).toBe('oficina');
    expect(nearestDoor({ x: 5.5, y: 4.2 }, [oficina, taberna])?.destino).toBe('taberna');
    expect(nearestDoor({ x: 3, y: 5.5 }, [oficina, taberna])).toBeNull();
  });

  it('mirrors the skin when walking west', () => {
    expect(facesLeft('SW')).toBe(true);
    expect(facesLeft('NW')).toBe(true);
    expect(facesLeft('SE')).toBe(false);
    expect(facesLeft('NE')).toBe(false);
  });
});
