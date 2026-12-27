import { type RaycastData, type RaycastResult, SnappingClass } from '@thatopen/fragments';
import { Line3, Plane, Vector3 } from 'three';
import { SnapCandidate, nearestSnap } from '../tools/snap';

const REACH = 0.02;

export async function snappedPoint(
  hit: RaycastResult,
  ray: RaycastData,
  eye: Vector3,
  clippingPlanes: readonly Plane[],
): Promise<Vector3> {
  const snaps = await hit.fragments.raycastWithSnapping({
    ...ray,
    snappingClasses: [SnappingClass.POINT, SnappingClass.LINE],
  });
  const candidates = (snaps ?? [])
    .map((snap) => candidateFrom(snap, hit.point))
    .filter(({ point }) => clippingPlanes.every((plane) => plane.distanceToPoint(point) >= 0));
  return nearestSnap(hit.point, candidates, hit.point.distanceTo(eye) * REACH);
}

function candidateFrom(snap: RaycastResult, hit: Vector3): SnapCandidate {
  const { snappedEdgeP1: start, snappedEdgeP2: end } = snap;
  if (snap.snappingClass !== SnappingClass.LINE || !start || !end) {
    return { point: snap.point, kind: 'vertex' };
  }
  const point = new Line3(start, end).closestPointToPoint(hit, true, new Vector3());
  return { point, kind: 'edge' };
}
