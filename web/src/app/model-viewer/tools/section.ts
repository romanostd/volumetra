import { Box3, Plane, Vector3 } from 'three';

export type SectionAxis = 'x' | 'y' | 'z';

export interface Section {
  readonly axis: SectionAxis;
  readonly position: number;
  readonly flipped: boolean;
}

export function sectionPlane({ min, max }: Box3, { axis, position, flipped }: Section): Plane {
  const direction = flipped ? 1 : -1;
  const cut = min[axis] + (max[axis] - min[axis]) * position;
  const normal = new Vector3();
  normal[axis] = direction;
  return new Plane(normal, -direction * cut);
}
