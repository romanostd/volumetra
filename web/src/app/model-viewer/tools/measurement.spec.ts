import { measure } from './measurement';

describe('measure', () => {
  it('splits a sloped distance into horizontal and vertical', () => {
    const distance = measure({ start: [1, 0, 1], end: [4, 12, 5] });

    expect(distance).toEqual({ total: 13, horizontal: 5, vertical: 12 });
  });

  it('gives a positive height when measuring downwards', () => {
    expect(measure({ start: [0, 2.7, 0], end: [0, 0, 0] }).vertical).toBe(2.7);
  });
});
