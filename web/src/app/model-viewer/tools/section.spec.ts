import { Box3, Vector3 } from 'three';
import { sectionPlane } from './section';

const box = new Box3(new Vector3(0, -2, 10), new Vector3(4, 8, 30));

function keeps(plane: ReturnType<typeof sectionPlane>, y: number): boolean {
  return plane.distanceToPoint(new Vector3(0, y, 0)) >= 0;
}

describe('sectionPlane', () => {
  it('keeps what is below a horizontal cut', () => {
    const plane = sectionPlane(box, { axis: 'y', position: 0.5, flipped: false });

    expect(keeps(plane, 2.9)).toBe(true);
    expect(keeps(plane, 3.1)).toBe(false);
  });

  it('keeps the other side when flipped', () => {
    const plane = sectionPlane(box, { axis: 'y', position: 0.5, flipped: true });

    expect(keeps(plane, 2.9)).toBe(false);
    expect(keeps(plane, 3.1)).toBe(true);
  });

  it('places the cut inside the box of the chosen axis', () => {
    const plane = sectionPlane(box, { axis: 'z', position: 0.25, flipped: false });

    expect(plane.distanceToPoint(new Vector3(0, 0, 15))).toBeCloseTo(0);
  });
});
