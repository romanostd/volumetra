import { OverlapCandidate, findOverlaps } from './overlaps';

type Point = [number, number, number];

function wall(modelId: string, globalId: string, min: Point, max: Point): OverlapCandidate {
  return { modelId, globalId, type: 'IfcWall', min, max };
}

function pairs(...elements: OverlapCandidate[]): string[] {
  return findOverlaps(elements).map(([a, b]) => `${a.globalId}+${b.globalId}`);
}

describe('findOverlaps', () => {
  const finished = wall('architecture', 'finished', [0, 0, 0], [5, 3, 0.2]);

  it('finds a structural wall inside the finished one', () => {
    expect(pairs(finished, wall('structure', 'core', [0, 0, 0.03], [5, 3, 0.17]))).toEqual([
      'finished+core',
    ]);
  });

  it('ignores walls that only meet at a corner', () => {
    expect(pairs(finished, wall('structure', 'side', [0, 0, 0], [0.2, 3, 5]))).toEqual([]);
  });

  it('ignores neighbours in the same model and the same element in two models', () => {
    expect(pairs(finished, { ...finished, globalId: 'twin' })).toEqual([]);
    expect(pairs(finished, { ...finished, modelId: 'structure' })).toEqual([]);
  });

  it('ignores another class in the same place', () => {
    const column = { ...finished, modelId: 'structure', globalId: 'column', type: 'IfcColumn' };
    expect(pairs(finished, column)).toEqual([]);
  });

  it('compares elements without thickness', () => {
    const sheet = wall('architecture', 'sheet', [0, 0, 0], [5, 3, 0]);
    expect(pairs(sheet, { ...sheet, modelId: 'structure', globalId: 'other' })).toEqual([
      'sheet+other',
    ]);
  });

  it('finds every pair no matter the order', () => {
    const far = wall('structure', 'far', [50, 0, 0], [55, 3, 0.2]);
    const long = wall('structure', 'long', [-1, 0, 0], [60, 3, 0.2]);
    expect(pairs(far, finished, long)).toEqual(['long+finished']);
  });
});
