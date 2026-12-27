import type { ViewDirection } from '../model-viewer/view-direction';
import summary from './summary.json';

export type ExampleId = keyof typeof summary;

export interface Example {
  id: ExampleId;
  elements: number;
  withQuantity: number;
  models: readonly string[];
  hasBudget: boolean;
  credit: string;
  license: { name: string; url: string };
  viewFrom: ViewDirection;
  roof: readonly string[];
  startsWithoutRoof: boolean;
  shownOnlyWhenChosen: readonly string[];
}

const TERRAIN_THAT_CUTS_THE_FLOOR = '3UdjywU2L4v9tTcFvuqwGp';
const SIGN_IN_SWEDISH = '1kRPPrPK119PBys6QizW2g';

const SINGLE_MODEL = { models: ['model'], hasBudget: true };

const buildingSmart = {
  credit: '© buildingSMART International Ltd.',
  license: { name: 'CC BY 4.0', url: 'https://creativecommons.org/licenses/by/4.0/' },
};

const bimWhale = {
  credit: '© 2020 André Wisén, BIM Whale',
  license: {
    name: 'MIT',
    url: 'https://github.com/andrewisen/bim-whale-ifc-samples/blob/595fa90e3af7120d004fcb37a79d8657f1d1c9c2/LICENSE',
  },
};

export const EXAMPLES: readonly Example[] = [
  {
    id: 'house',
    ...summary.house,
    ...SINGLE_MODEL,
    ...bimWhale,
    viewFrom: [0.35, 0.6, 0.6],
    roof: ['1yETHMphv6LwABqR0Pbs5g', '1yETHMphv6LwABqR4Pbs5g'],
    startsWithoutRoof: true,
    shownOnlyWhenChosen: [TERRAIN_THAT_CUTS_THE_FLOOR, SIGN_IN_SWEDISH],
  },
  {
    id: 'building',
    ...summary.building,
    ...SINGLE_MODEL,
    ...bimWhale,
    viewFrom: [-0.6, 0.5, -0.7],
    roof: [],
    startsWithoutRoof: false,
    shownOnlyWhenChosen: [],
  },
  {
    id: 'federated',
    ...summary.federated,
    ...buildingSmart,
    models: ['architecture', 'structural', 'hvac', 'landscaping'],
    hasBudget: false,
    viewFrom: [0.7, 0.45, 0.85],
    roof: [],
    startsWithoutRoof: false,
    shownOnlyWhenChosen: [],
  },
  {
    id: 'missing-data',
    ...summary['missing-data'],
    ...SINGLE_MODEL,
    ...buildingSmart,
    viewFrom: [0.7, 0.45, 0.85],
    roof: ['0ZTBBPo6f6bxqV2K7Oelrq', '12UVOn4wvAJPMUExKdZLb8'],
    startsWithoutRoof: false,
    shownOnlyWhenChosen: [],
  },
];

export function findExample(id: string): Example | undefined {
  return EXAMPLES.find((example) => example.id === id);
}

export function exampleFile(
  id: ExampleId,
  file: `${string}.frag` | 'takeoff.json' | 'budget.json' | 'preview.webp',
): string {
  return `examples/${id}/${file}`;
}
