import { CostReference } from './budget';
import { closestIn, groupPriceTables, optionsOf } from './price-tables';

const table = (source: string, state: string, month: string, basis: string): CostReference => ({
  id: [source, state, month, basis].join('-'),
  source,
  state,
  month,
  basis,
  credit: '',
  url: '',
  isFictional: false,
});

const tables = [
  table('SINAPI', 'SP', '2026-11', 'sem'),
  table('SINAPI', 'AC', '2026-11', 'sem'),
  table('SINAPI', 'SP', '2026-11', 'com'),
  table('SINAPI', 'AC', '2026-11', 'com'),
  table('SINAPI', 'SP', '2026-10', 'sem'),
];

describe('price tables', () => {
  it('groups by source and month, in the order they came', () => {
    expect(groupPriceTables(tables).map(({ key }) => key)).toEqual([
      'SINAPI 2026-11',
      'SINAPI 2026-10',
    ]);
  });

  it('offers each state and basis once', () => {
    const [latest] = groupPriceTables(tables);

    expect(optionsOf(latest, 'state')).toEqual(['AC', 'SP']);
    expect(optionsOf(latest, 'basis')).toEqual(['sem', 'com']);
  });

  it('changes one field and keeps the other, and prefers the state when both cannot stay', () => {
    const [latest, previous] = groupPriceTables(tables);

    expect(closestIn(latest, { state: 'AC', basis: 'com' })).toBe(tables[3]);
    expect(closestIn(latest, { state: 'AC', basis: 'outra' }).state).toBe('AC');
    expect(closestIn(previous, { state: 'AC', basis: 'com' })).toBe(tables[4]);
  });
});
