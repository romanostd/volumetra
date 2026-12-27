import type { components } from '../api/contract';

export type Budget = components['schemas']['Budget'];
export type BudgetItem = components['schemas']['BudgetItem'];
export type BudgetChoice = components['schemas']['BudgetChoice'];
export type Composition = components['schemas']['Composition'];
export type CostReference = components['schemas']['CostReference'];

export type PublishedMonth = components['schemas']['PublishedMonth'];

export const COUNT = 'Count';

export interface MeasureOption {
  name: string;
  unit: string;
}

export type SinapiBasis = components['schemas']['SinapiBasis'];
