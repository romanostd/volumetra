import { Budget, BudgetItem } from './budget';
import { estimateAll, estimateSelection } from './estimate';

const cement = { code: 'I1', description: 'Cimento', unit: 'kg', kind: 'Material' } as const;
const mason = { code: 'I2', description: 'Pedreiro', unit: 'h', kind: 'Labor' } as const;

const item = (code: string, changes: Partial<BudgetItem> = {}): BudgetItem => ({
  line: 'a',
  code,
  description: code,
  unit: 'm²',
  unitCost: 0.1,
  measure: 'NetSideArea',
  factor: 1,
  quantity: 3,
  total: 0.3,
  issue: null,
  elements: 2,
  measuredElements: 2,
  elementCosts: { a: 0.1, b: 0.2 },
  elementQuantities: { a: 1, b: 2 },
  inputs: [
    { input: cement, quantity: 10 },
    { input: mason, quantity: 0.5 },
  ],
  ...changes,
});

const budget = (...items: BudgetItem[]): Budget => ({
  reference: {} as Budget['reference'],
  items,
  total: 0.6,
  costedElements: 2,
  elements: 2,
});

describe('estimate', () => {
  it('adds the same input of different compositions', () => {
    const estimate = estimateAll(budget(item('x'), item('y')));

    expect(estimate.total).toBe(0.6);
    expect(estimate.materials).toEqual([{ ...cement, quantity: 60 }]);
    expect(estimate.otherInputs).toEqual([{ ...mason, quantity: 3 }]);
  });

  it('covers only the chosen elements, each of them once', () => {
    const estimate = estimateSelection(budget(item('x'), item('y')), ['a', 'a', 'fora']);

    expect(estimate.total).toBe(0.2);
    expect(estimate.materials).toEqual([{ ...cement, quantity: 20 }]);
  });

  it('adds money in cents', () => {
    expect(estimateSelection(budget(item('x')), ['a', 'b']).total).toBe(0.3);
  });

  it('keeps an input without classification among the materials', () => {
    const door = { code: 'I3', description: 'Porta', unit: 'un', kind: 'Unclassified' } as const;
    const estimate = estimateAll(budget(item('x', { inputs: [{ input: door, quantity: 1 }] })));

    expect(estimate.materials).toEqual([{ ...door, quantity: 3 }]);
  });

  it('tells which compositions have no inputs', () => {
    const unknown = item('z', { inputs: null });

    expect(estimateAll(budget(unknown)).withoutInputs).toEqual([unknown]);
    expect(estimateSelection(budget(unknown), ['fora']).withoutInputs).toEqual([]);
  });
});
