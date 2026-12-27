import { Vector3 } from 'three';

export interface SnapCandidate {
  readonly point: Vector3;
  readonly kind: 'vertex' | 'edge';
}

export function nearestSnap(
  hit: Vector3,
  candidates: readonly SnapCandidate[],
  reach: number,
): Vector3 {
  const near = candidates.filter(({ point }) => point.distanceTo(hit) <= reach);
  const vertices = near.filter(({ kind }) => kind === 'vertex');
  const [nearest] = (vertices.length ? vertices : near).sort(
    (a, b) => a.point.distanceTo(hit) - b.point.distanceTo(hit),
  );
  return nearest?.point ?? hit;
}
