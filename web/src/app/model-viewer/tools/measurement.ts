import { Vector3 } from 'three';

export type Point3 = readonly [x: number, y: number, z: number];

export interface Measurement {
  readonly start: Point3;
  readonly end: Point3;
}

export interface MeasuredDistance {
  readonly total: number;
  readonly horizontal: number;
  readonly vertical: number;
}

export function measure({ start, end }: Measurement): MeasuredDistance {
  const [x, y, z] = new Vector3(...end).sub(new Vector3(...start)).toArray();
  return { total: Math.hypot(x, y, z), horizontal: Math.hypot(x, z), vertical: Math.abs(y) };
}
