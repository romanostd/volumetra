import { Box3, Vector3 } from 'three';
import type { ViewDirection } from '../view-direction';

const PORTRAIT_MARGIN = 1.2;

export interface Viewport {
  width: number;
  height: number;
}

export interface CameraPlacement {
  position: Vector3;
  target: Vector3;
}

export function frameBounds(
  bounds: Box3,
  from: ViewDirection,
  { width, height }: Viewport,
): CameraPlacement {
  const diagonal = bounds.max.distanceTo(bounds.min);
  const distance = diagonal * Math.max(1, (PORTRAIT_MARGIN * height) / width);
  const target = bounds.getCenter(new Vector3());
  return { position: new Vector3(...from).multiplyScalar(distance).add(target), target };
}
