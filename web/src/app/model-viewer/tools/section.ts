import { Box3, Plane, Vector3 } from 'three';

const SIDE_MARGIN = 0.1;

export type SectionAxis = 'x' | 'y' | 'z';

export interface Section {
  readonly axis: SectionAxis;
  readonly position: number;
  readonly flipped: boolean;
}

export function sectionBounds(building: Box3, visible: Box3): Box3 {
  if (visible.isEmpty()) return building;
  const margin = building.min.distanceTo(building.max) * SIDE_MARGIN;
  const around = building.clone().expandByScalar(margin).intersect(visible);
  if (around.isEmpty()) return visible;
  around.min.y = visible.min.y;
  around.max.y = visible.max.y;
  return around;
}

export function sectionPlane({ min, max }: Box3, { axis, position, flipped }: Section): Plane {
  const direction = flipped ? 1 : -1;
  const cut = min[axis] + (max[axis] - min[axis]) * position;
  const normal = new Vector3();
  normal[axis] = direction;
  return new Plane(normal, -direction * cut);
}
