import type { ViewDirection } from '../model-viewer/view-direction';
import summary from './summary.json';

export type ExampleId = keyof typeof summary;

export interface Example {
  id: ExampleId;
  elements: number;
  withQuantity: number;
  credit: string;
  license: { name: string; url: string };
  viewFrom: ViewDirection;
  /** GlobalIds das águas do telhado, que podem sair da frente. */
  roof: readonly string[];
  startsWithoutRoof: boolean;
  /** Só aparecem se forem escolhidos na lista. */
  outOfTheWay: readonly string[];
}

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
    ...bimWhale,
    viewFrom: [0.35, 0.6, 0.6],
    roof: ['1yETHMphv6LwABqR0Pbs5g', '1yETHMphv6LwABqR4Pbs5g'],
    startsWithoutRoof: true,
    // O terreno corta o piso da casa, e um letreiro 3D avisa que o projeto está em sueco.
    outOfTheWay: ['3UdjywU2L4v9tTcFvuqwGp', '1kRPPrPK119PBys6QizW2g'],
  },
  {
    id: 'building',
    ...summary.building,
    ...bimWhale,
    viewFrom: [-0.6, 0.5, -0.7],
    roof: [],
    startsWithoutRoof: false,
    outOfTheWay: [],
  },
  {
    id: 'missing-data',
    ...summary['missing-data'],
    credit: '© buildingSMART International Ltd.',
    license: { name: 'CC BY 4.0', url: 'https://creativecommons.org/licenses/by/4.0/' },
    viewFrom: [0.7, 0.45, 0.85],
    roof: ['0ZTBBPo6f6bxqV2K7Oelrq', '12UVOn4wvAJPMUExKdZLb8'],
    startsWithoutRoof: false,
    outOfTheWay: [],
  },
];

export function findExample(id: string): Example | undefined {
  return EXAMPLES.find((example) => example.id === id);
}

/** Caminho relativo ao `base href`: o site publicado não fica na raiz do domínio. */
export function exampleFile(
  id: ExampleId,
  file: 'model.frag' | 'takeoff.json' | 'budget.json' | 'preview.webp',
): string {
  return `examples/${id}/${file}`;
}
