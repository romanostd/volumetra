import type { components } from '../api/contract';

export type ModelTakeoff = components['schemas']['ModelTakeoff'];
export type TakeoffElement = components['schemas']['TakeoffElement'];
export type TakeoffLine = components['schemas']['TakeoffLine'];
export type CheckedQuantity = components['schemas']['CheckedQuantity'];
export type ProjectTakeoff = components['schemas']['ProjectTakeoff'];
export type Repetition = components['schemas']['Repetition'];
export type Material = components['schemas']['Material'];

export function isMeasured(element: TakeoffElement): boolean {
  return element.measuredInParts || element.quantities.some((quantity) => quantity.used);
}
