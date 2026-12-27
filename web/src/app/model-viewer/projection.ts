import { Camera, Matrix4, Vector4 } from 'three';
import type { Point } from './viewer-model';

export interface ScreenPoint {
  readonly x: number;
  readonly y: number;
}

export type Projection = (point: Point) => ScreenPoint | null;

export function projectionOf(camera: Camera, width: number, height: number): Projection {
  const toClip = new Matrix4().multiplyMatrices(camera.projectionMatrix, camera.matrixWorldInverse);
  return (point) => {
    const { x, y, w } = new Vector4(...point, 1).applyMatrix4(toClip);
    if (w <= 0) return null;
    return { x: ((x / w + 1) * width) / 2, y: ((1 - y / w) * height) / 2 };
  };
}
