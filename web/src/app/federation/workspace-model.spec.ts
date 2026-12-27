import type { ProjectTakeoff, TakeoffElement } from '../takeoff/takeoff';
import { WorkspaceModel, countedElsewhere, elementsOf, overlapsBetween } from './workspace-model';

const element = (globalId: string, type: string): TakeoffElement => ({
  globalId,
  type,
  name: null,
  typeName: null,
  materials: [],
  quantities: [],
  measuredInParts: false,
});

const model = (id: string, ...elements: TakeoffElement[]): WorkspaceModel => ({
  id,
  name: id,
  url: null,
  takeoff: { elements, lines: [] },
});

describe('federated elements', () => {
  const takeoff: ProjectTakeoff = {
    models: [],
    countRepetitions: false,
    repetitions: [
      {
        globalId: 'chimney',
        type: 'IfcChimney',
        name: null,
        countedIn: 'structure',
        repeatedIn: ['architecture', 'hvac'],
        hasDifferentQuantities: false,
      },
    ],
  };

  it('says in which model a repeated element counts', () => {
    expect([...countedElsewhere(takeoff)]).toEqual([
      ['architecture/chimney', 'structure'],
      ['hvac/chimney', 'structure'],
    ]);
  });

  it('leaves nothing out when the person asked to count them all', () => {
    expect(countedElsewhere({ ...takeoff, countRepetitions: true }).size).toBe(0);
    expect(countedElsewhere(undefined).size).toBe(0);
  });

  it('compares walls drawn in different ways and ignores what is not in the takeoff', () => {
    const elements = elementsOf([
      model('architecture', element('a', 'IfcWallStandardCase')),
      model('structure', element('b', 'IfcWall')),
    ]);
    const box = { min: [0, 0, 0], max: [1, 1, 1] } as const;
    const overlaps = overlapsBetween(elements, {
      farFromFirst: [],
      elements: [
        { modelId: 'architecture', globalId: 'a', ...box },
        { modelId: 'structure', globalId: 'b', ...box },
        { modelId: 'structure', globalId: 'terrain', ...box },
      ],
    });

    expect(overlaps.map(([a, b]) => [a.globalId, b.globalId])).toEqual([['a', 'b']]);
  });
});
