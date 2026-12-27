import {
  type FragmentsModel,
  type RaycastData,
  type RaycastResult,
  SnappingClass,
} from '@thatopen/fragments';
import { Line3, Plane, Vector3 } from 'three';
import { SnapCandidate, nearestSnap } from './snap';

const SNAP_REACH = 0.02;

export async function closestHit(
  models: readonly FragmentsModel[],
  ray: RaycastData,
): Promise<RaycastResult | null> {
  const hits = await Promise.all(models.map((model) => model.raycast(ray)));
  return hits.reduce(
    (closest, hit) => (hit && (!closest || hit.distance < closest.distance) ? hit : closest),
    null,
  );
}

export async function measurablePoint(
  models: readonly FragmentsModel[],
  ray: RaycastData,
  clippingPlanes: readonly Plane[],
): Promise<Vector3 | null> {
  const hit = await closestHit(models, ray);
  if (!hit) return null;
  const snaps = await hit.fragments.raycastWithSnapping({
    ...ray,
    snappingClasses: [SnappingClass.POINT, SnappingClass.LINE],
  });
  const candidates = (snaps ?? [])
    .map((snap) => candidateFrom(snap, hit.point))
    .filter(({ point }) => clippingPlanes.every((plane) => plane.distanceToPoint(point) >= 0));
  return nearestSnap(hit.point, candidates, hit.distance * SNAP_REACH);
}

function candidateFrom(snap: RaycastResult, hit: Vector3): SnapCandidate {
  const { snappedEdgeP1: start, snappedEdgeP2: end } = snap;
  if (snap.snappingClass !== SnappingClass.LINE || !start || !end) {
    return { point: snap.point, kind: 'vertex' };
  }
  const point = new Line3(start, end).closestPointToPoint(hit, true, new Vector3());
  return { point, kind: 'edge' };
}
