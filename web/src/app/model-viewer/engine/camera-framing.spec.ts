import { Box3, Vector3 } from 'three';
import { frameBounds } from './camera-framing';

describe('frameBounds', () => {
  const bounds = new Box3(new Vector3(2, 0, 0), new Vector3(2, 6, 8));

  it('looks at the center of the building from the requested direction', () => {
    const { position, target } = frameBounds(bounds, [1, 0, -1], { width: 1600, height: 900 });

    expect(target.toArray()).toEqual([2, 3, 4]);
    expect(position.toArray()).toEqual([12, 3, -6]);
  });

  it('steps back on a portrait screen, where the width limits what fits', () => {
    const { position } = frameBounds(bounds, [1, 0, 0], { width: 500, height: 1000 });

    expect(position.x).toBeCloseTo(26);
  });
});
