// Geometria do roadmap no viewBox 0 0 100 100: marcos em zigue-zague de cima para baixo.
export interface RoadmapPoint {
  x: number;
  y: number;
}

const TOP = 7;
const BOTTOM = 93;
const LEFT = 12;
const RIGHT = 34;

export function roadmapPoints(count: number): RoadmapPoint[] {
  if (count <= 0) return [];
  if (count === 1) return [{ x: LEFT, y: 50 }];
  const step = (BOTTOM - TOP) / (count - 1);
  return Array.from({ length: count }, (_, i) => ({ x: i % 2 === 0 ? LEFT : RIGHT, y: TOP + i * step }));
}

// Curvas em S entre os marcos (controles na altura do meio), formando um caminho sinuoso.
export function roadmapPath(points: RoadmapPoint[]): string {
  if (points.length === 0) return '';
  const [first, ...rest] = points;
  let d = `M ${first.x} ${first.y}`;
  let prev = first;
  for (const p of rest) {
    const mid = (prev.y + p.y) / 2;
    d += ` C ${prev.x} ${mid}, ${p.x} ${mid}, ${p.x} ${p.y}`;
    prev = p;
  }
  return d;
}
