import { elementKey } from '../selection/element-ref';
import type { ModelTakeoff, ProjectTakeoff, TakeoffElement } from '../takeoff/takeoff';
import type { ModelPlacement } from '../model-viewer/viewer-model';
import { Overlap, findOverlaps } from './overlaps';

export interface WorkspaceModel {
  readonly id: string;
  readonly name: string;
  readonly url: string | null;
  readonly takeoff: ModelTakeoff | undefined;
}

export interface FederatedElement extends TakeoffElement {
  readonly modelId: string;
}

export function elementsOf(models: readonly WorkspaceModel[]): FederatedElement[] {
  return models.flatMap(({ id, takeoff }) =>
    (takeoff?.elements ?? []).map((element) => ({ ...element, modelId: id })),
  );
}

export function countedElsewhere(takeoff: ProjectTakeoff | undefined): ReadonlyMap<string, string> {
  if (!takeoff || takeoff.countRepetitions) return new Map();
  return new Map(
    takeoff.repetitions.flatMap(({ globalId, countedIn, repeatedIn }) =>
      repeatedIn.map((modelId) => [elementKey({ modelId, globalId }), countedIn] as const),
    ),
  );
}

export function overlapsBetween(
  elements: readonly FederatedElement[],
  placement: ModelPlacement | undefined,
): Overlap[] {
  if (!placement) return [];
  const types = new Map(elements.map((element) => [elementKey(element), canonical(element.type)]));
  return findOverlaps(
    placement.elements.flatMap((placed) => {
      const type = types.get(elementKey(placed));
      return type ? [{ ...placed, type }] : [];
    }),
  );
}

function canonical(type: string): string {
  return type.replace(/(Standard|Elemented)Case$/, '');
}
