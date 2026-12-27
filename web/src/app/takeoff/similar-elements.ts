import { ElementRef, elementKey } from '../selection/element-ref';
import type { ModelTakeoff, TakeoffLine } from './takeoff';

export interface ModelWithTakeoff {
  readonly id: string;
  readonly takeoff: ModelTakeoff | undefined;
}

export function similarElements(
  models: readonly ModelWithTakeoff[],
  chosen: readonly ElementRef[],
): ElementRef[] {
  const chosenKeys = new Set(chosen.map(elementKey));
  const lines = models.flatMap(({ id, takeoff }) =>
    (takeoff?.lines ?? []).map((line) => ({
      kind: kindOf(line),
      elements: line.elementIds.map((globalId) => ({ modelId: id, globalId })),
    })),
  );
  const chosenKinds = new Set(
    lines
      .filter(({ elements }) => elements.some((element) => chosenKeys.has(elementKey(element))))
      .map(({ kind }) => kind),
  );
  return lines.filter(({ kind }) => chosenKinds.has(kind)).flatMap(({ elements }) => elements);
}

function kindOf({ type, typeName, materials }: TakeoffLine): string {
  return JSON.stringify([
    type,
    typeName,
    materials.map(({ name, thickness }) => [name, thickness]),
  ]);
}
