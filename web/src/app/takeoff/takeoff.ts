import type { components } from '../api/contract';

export type ModelTakeoff = components['schemas']['ModelTakeoff'];
export type TakeoffElement = components['schemas']['TakeoffElement'];
export type TakeoffLine = components['schemas']['TakeoffLine'];
export type CheckedQuantity = components['schemas']['CheckedQuantity'];
export type Material = components['schemas']['Material'];

/** Entra em algum total, direto ou pelas partes. */
export function isMeasured(element: TakeoffElement): boolean {
  return element.measuredInParts || element.quantities.some((quantity) => quantity.used);
}
