import type { CRSData } from '@thatopen/fragments';
import { Matrix4, Vector3 } from 'three';

export type Georeference = Pick<CRSData, 'name' | 'mapUnit' | 'mapConversion'>;

export function georeferenceShift(
  base: Georeference | null,
  other: Georeference | null,
  sceneOrigin: Vector3,
): Matrix4 | null {
  const from = other?.mapConversion;
  const to = base?.mapConversion;
  if (!from || !to || !base.name || base.name !== other.name) return null;
  if (base.mapUnit !== 'METRE' || other.mapUnit !== 'METRE') return null;

  const baseAngle = Math.atan2(to.xAxisOrdinate, to.xAxisAbscissa);
  const angle = Math.atan2(from.xAxisOrdinate, from.xAxisAbscissa) - baseAngle;
  const east = from.eastings - to.eastings;
  const north = from.northings - to.northings;
  const translation = new Matrix4().makeTranslation(
    Math.cos(baseAngle) * east + Math.sin(baseAngle) * north,
    from.orthogonalHeight - to.orthogonalHeight,
    Math.sin(baseAngle) * east - Math.cos(baseAngle) * north,
  );
  const { x, y, z } = sceneOrigin;
  return new Matrix4()
    .makeTranslation(x, y, z)
    .multiply(translation)
    .multiply(new Matrix4().makeRotationY(angle))
    .multiply(new Matrix4().makeTranslation(-x, -y, -z));
}
