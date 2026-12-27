import type { ElementRef } from '../selection/element-ref';
import type { Point } from '../model-viewer/viewer-model';

export interface OverlapCandidate extends ElementRef {
  readonly type: string;
  readonly min: Point;
  readonly max: Point;
}

export type Overlap = readonly [OverlapCandidate, OverlapCandidate];

const SHARED_VOLUME = 0.7;
const THINNEST = 0.001;

export function findOverlaps(elements: readonly OverlapCandidate[]): Overlap[] {
  const byType = Map.groupBy(elements, ({ type }) => type);
  return [...byType.values()].flatMap(overlapsAlongX);
}

function overlapsAlongX(elements: readonly OverlapCandidate[]): Overlap[] {
  const overlaps: Overlap[] = [];
  let open: OverlapCandidate[] = [];
  for (const element of elements.toSorted((a, b) => a.min[0] - b.min[0])) {
    open = open.filter((earlier) => earlier.max[0] >= element.min[0]);
    for (const earlier of open) {
      if (isOtherElement(earlier, element) && sharedVolume(earlier, element) >= SHARED_VOLUME) {
        overlaps.push([earlier, element]);
      }
    }
    open.push(element);
  }
  return overlaps;
}

function isOtherElement(a: OverlapCandidate, b: OverlapCandidate): boolean {
  return a.modelId !== b.modelId && a.globalId !== b.globalId;
}

function sharedVolume(a: OverlapCandidate, b: OverlapCandidate): number {
  let shared = 1;
  for (const axis of [0, 1, 2] as const) {
    const common = Math.min(a.max[axis], b.max[axis]) - Math.max(a.min[axis], b.min[axis]);
    if (common < 0) return 0;
    shared *= Math.max(common, THINNEST);
  }
  return shared / Math.min(volume(a), volume(b));
}

function volume({ min, max }: OverlapCandidate): number {
  return min.reduce((product, start, axis) => product * Math.max(max[axis] - start, THINNEST), 1);
}
