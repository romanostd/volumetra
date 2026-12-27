import { Vector3 } from 'three';
import { nearestSnap } from './snap';

const hit = new Vector3(0, 0, 0);

describe('nearestSnap', () => {
  it('prefers a corner over a closer edge', () => {
    const corner = new Vector3(0.2, 0, 0);
    const edge = new Vector3(0.1, 0, 0);

    const point = nearestSnap(
      hit,
      [
        { point: edge, kind: 'edge' },
        { point: corner, kind: 'vertex' },
      ],
      0.3,
    );

    expect(point).toBe(corner);
  });

  it('ignores what is out of reach, such as a corner behind the wall', () => {
    const behind = new Vector3(0, 0, -5);

    expect(nearestSnap(hit, [{ point: behind, kind: 'vertex' }], 0.3)).toBe(hit);
  });
});
