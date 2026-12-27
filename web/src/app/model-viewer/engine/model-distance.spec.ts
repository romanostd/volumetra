import { Box3, Vector3 } from 'three';
import { isFar } from './model-distance';

const cube = (x: number, size = 10) =>
  new Box3(new Vector3(x, 0, 0), new Vector3(x + size, size, size));

describe('isFar', () => {
  it('accepts models that touch, overlap or stand side by side', () => {
    expect(isFar(cube(0), cube(5))).toBe(false);
    expect(isFar(cube(0), cube(12))).toBe(false);
    expect(isFar(cube(0), cube(-22))).toBe(false);
  });

  it('points out a model beyond its own size, on either side', () => {
    expect(isFar(cube(0), cube(500))).toBe(true);
    expect(isFar(cube(500), cube(0))).toBe(true);
  });

  it('accepts a small model near a large site', () => {
    expect(isFar(cube(0, 1000), cube(1200))).toBe(false);
  });
});
