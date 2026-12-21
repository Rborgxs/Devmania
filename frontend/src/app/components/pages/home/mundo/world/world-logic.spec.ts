import { assetUrl, directionOf, distanceToRect, doorLabel, nearest, nextWaypoint, props, routePoints, velocityOf, WALK_SPEED, RUN_MULTIPLIER } from './world-logic';

const none = { up: false, down: false, left: false, right: false };

describe('world-logic', () => {
  it('walks at constant speed, faster when running, and diagonals are normalized', () => {
    expect(velocityOf({ ...none, right: true }, false)).toEqual({ x: WALK_SPEED, y: 0 });
    expect(velocityOf({ ...none, up: true }, true).y).toBeCloseTo(-WALK_SPEED * RUN_MULTIPLIER);
    const diagonal = velocityOf({ ...none, down: true, left: true }, false);
    expect(Math.hypot(diagonal.x, diagonal.y)).toBeCloseTo(WALK_SPEED);
    expect(velocityOf(none, true)).toEqual({ x: 0, y: 0 });
  });

  it('uses the horizontal animation on diagonals and keeps the last direction when stopped', () => {
    expect(directionOf({ x: 50, y: -50 }, 'baixo')).toBe('direita');
    expect(directionOf({ x: -1, y: 1 }, 'baixo')).toBe('esquerda');
    expect(directionOf({ x: 0, y: -3 }, 'baixo')).toBe('cima');
    expect(directionOf({ x: 0, y: 0 }, 'esquerda')).toBe('esquerda');
  });

  it('finds the nearest interaction within reach', () => {
    const mesa = { id: 'mesa', area: { x: 100, y: 100, width: 32, height: 16 } };
    const estante = { id: 'estante', area: { x: 200, y: 100, width: 16, height: 16 } };
    expect(distanceToRect({ x: 110, y: 105 }, mesa.area)).toBe(0);
    expect(nearest({ x: 116, y: 130 }, [mesa, estante])?.id).toBe('mesa');
    expect(nearest({ x: 150, y: 150 }, [mesa, estante])).toBeNull();
  });

  it('opens doors only from up close', () => {
    const porta = { id: 'porta', area: { x: 100, y: 100, width: 16, height: 16 }, reach: 14 };
    expect(nearest({ x: 108, y: 125 }, [porta])?.id).toBe('porta');
    expect(nearest({ x: 108, y: 135 }, [porta])).toBeNull();
    expect(doorLabel('loja')).toBe('entrar no Shopping');
    expect(doorLabel('mundo')).toBe('sair');
  });

  it('reads Tiled properties, routes and image paths', () => {
    expect(props({ properties: [{ name: 'abre', value: 'loja' }] })).toEqual({ abre: 'loja' });
    expect(routePoints({ x: 10, y: 20, polyline: [{ x: 0, y: 0 }, { x: 16, y: 0 }] })).toEqual([{ x: 10, y: 20 }, { x: 26, y: 20 }]);
    expect(nextWaypoint({ x: 26, y: 20 }, [{ x: 10, y: 20 }, { x: 26, y: 20 }], 1)).toBe(0);
    expect(nextWaypoint({ x: 0, y: 0 }, [{ x: 10, y: 20 }, { x: 26, y: 20 }], 1)).toBe(1);
    expect(assetUrl('../tilesets/casa/exterior.png')).toBe('/game/tilesets/casa/exterior.png');
  });
});
