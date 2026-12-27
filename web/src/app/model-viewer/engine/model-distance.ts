import type { Box3 } from 'three';

export function isFar(base: Box3, other: Box3): boolean {
  const size = Math.max(base.min.distanceTo(base.max), other.min.distanceTo(other.max));
  const gap = other.min
    .clone()
    .sub(base.max)
    .max(base.min.clone().sub(other.max))
    .clampScalar(0, Infinity);
  return gap.length() > size;
}
