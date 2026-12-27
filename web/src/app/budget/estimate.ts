import type { components } from '../api/contract';
import { ElementRef, elementKey } from '../selection/element-ref';
import { Budget, BudgetItem } from './budget';

type Input = components['schemas']['Input'];

export interface InputNeed extends Input {
  quantity: number;
}

export interface Estimate {
  total: number;
  materials: InputNeed[];
  otherInputs: InputNeed[];
  withoutInputs: BudgetItem[];
}

export function estimateAll(budget: Budget): Estimate {
  return {
    total: budget.total,
    ...inputsOf(budget.items.map((item) => ({ item, quantity: item.quantity ?? 0 }))),
  };
}

export function estimateSelection(budget: Budget, selection: readonly ElementRef[]): Estimate {
  const elements = [
    ...new Map(selection.map((element) => [elementKey(element), element])).values(),
  ];
  const chosen = budget.items.map((item) => ({
    item,
    ids: elements.filter(({ modelId }) => modelId === item.model).map(({ globalId }) => globalId),
  }));
  const costs = chosen.flatMap(({ item, ids }) => ids.map((id) => item.elementCosts[id] ?? 0));
  return {
    total: costs.reduce((cents, cost) => cents + Math.round(cost * 100), 0) / 100,
    ...inputsOf(
      chosen.map(({ item, ids }) => ({
        item,
        quantity: ids.reduce((sum, id) => sum + (item.elementQuantities[id] ?? 0), 0),
      })),
    ),
  };
}

function inputsOf(needs: { item: BudgetItem; quantity: number }[]): Omit<Estimate, 'total'> {
  const used = needs.filter(({ quantity }) => quantity > 0);
  const inputs = new Map<string, InputNeed>();
  for (const { item, quantity } of used) {
    for (const { input, quantity: perUnit } of item.inputs ?? []) {
      const before = inputs.get(input.code)?.quantity ?? 0;
      inputs.set(input.code, { ...input, quantity: before + perUnit * quantity });
    }
  }

  const sorted = [...inputs.values()].sort((a, b) => a.description.localeCompare(b.description));
  return {
    materials: sorted.filter(({ kind }) => mayBeMaterial(kind)),
    otherInputs: sorted.filter(({ kind }) => !mayBeMaterial(kind)),
    withoutInputs: used.filter(({ item }) => !item.inputs).map(({ item }) => item),
  };
}

function mayBeMaterial(kind: Input['kind']): boolean {
  return kind === 'Material' || kind === 'Unclassified';
}
