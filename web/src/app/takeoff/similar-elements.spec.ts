import { similarElements } from './similar-elements';
import type { TakeoffLine } from './takeoff';

const brick = [{ name: 'brick', thickness: 0.14 }];

function line(elementIds: string[], change: Partial<TakeoffLine> = {}): TakeoffLine {
  return {
    id: 'line',
    type: 'IfcWall',
    typeName: 'Outer',
    materials: brick,
    totals: [],
    elementIds,
    ...change,
  };
}

function model(id: string, lines: TakeoffLine[]) {
  return { id, takeoff: { lines, elements: [] } };
}

describe('similarElements', () => {
  it('finds the same class, type and material in every model', () => {
    const models = [model('a', [line(['1', '2'])]), model('b', [line(['3'])])];

    expect(similarElements(models, [{ modelId: 'a', globalId: '1' }])).toEqual([
      { modelId: 'a', globalId: '1' },
      { modelId: 'a', globalId: '2' },
      { modelId: 'b', globalId: '3' },
    ]);
  });

  it('leaves out another thickness of the same material', () => {
    const thin = line(['3'], { materials: [{ name: 'brick', thickness: 0.09 }] });
    const models = [model('a', [line(['1']), thin])];

    expect(similarElements(models, [{ modelId: 'a', globalId: '1' }])).toHaveLength(1);
  });

  it('does not mix equal ids from different models', () => {
    const models = [model('a', [line(['1'])]), model('b', [line(['1'], { type: 'IfcSlab' })])];

    expect(similarElements(models, [{ modelId: 'b', globalId: '1' }])).toEqual([
      { modelId: 'b', globalId: '1' },
    ]);
  });

  it('finds nothing for an item outside the takeoff, such as the terrain', () => {
    const models = [model('a', [line(['1'])])];

    expect(similarElements(models, [{ modelId: 'a', globalId: 'terrain' }])).toEqual([]);
  });
});
