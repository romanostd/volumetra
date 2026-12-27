import { CostReference } from './budget';

export interface PriceTableGroup {
  key: string;
  source: string;
  month: string;
  references: readonly CostReference[];
}

export type PriceTableField = 'state' | 'basis';

export function groupPriceTables(references: readonly CostReference[]): PriceTableGroup[] {
  return [...Map.groupBy(references, groupKey)].map(([key, group]) => ({
    key,
    source: group[0].source,
    month: group[0].month,
    references: group,
  }));
}

export function groupKey({ source, month }: CostReference): string {
  return `${source} ${month}`;
}

export function optionsOf(group: PriceTableGroup, field: PriceTableField): string[] {
  const values = [...new Set(group.references.map((reference) => reference[field]))];
  return field === 'state' ? values.sort() : values;
}

export function closestIn(
  group: PriceTableGroup,
  wanted: Partial<Pick<CostReference, PriceTableField>>,
): CostReference {
  const score = (reference: CostReference) =>
    (reference.state === wanted.state ? 2 : 0) + (reference.basis === wanted.basis ? 1 : 0);
  return group.references.reduce((best, next) => (score(next) > score(best) ? next : best));
}
