import type { FragmentsModel } from '@thatopen/fragments';
import { Box3 } from 'three';
import type { PlacedElement } from '../viewer-model';
import { buildingBounds, paintableIdsOf, visibleGlobalIds } from './model-items';
import { ModelAppearance, ModelPainter } from './model-painter';

export class OpenModel {
  readonly id: string;
  private readonly painter: ModelPainter;

  constructor(
    readonly model: FragmentsModel,
    signal: AbortSignal,
  ) {
    this.id = model.modelId;
    this.painter = new ModelPainter(model, signal);
  }

  get isVisible(): boolean {
    return this.model.object.visible;
  }

  set isVisible(visible: boolean) {
    this.model.object.visible = visible;
  }

  get box(): Box3 {
    return this.model.box;
  }

  show(appearance: ModelAppearance): Promise<void> {
    return this.painter.show(appearance);
  }

  clickableGlobalIds(): Promise<string[]> {
    return visibleGlobalIds(this.model);
  }

  buildingBounds(): Promise<Box3 | null> {
    return buildingBounds(this.model);
  }

  async hasAnyInScene(globalIds: readonly string[]): Promise<boolean> {
    return (await paintableIdsOf(this.model, globalIds)).length > 0;
  }

  async placedElements(): Promise<PlacedElement[]> {
    const localIds = await this.model.getItemsIdsWithGeometry();
    const [globalIds, boxes] = await Promise.all([
      this.model.getGuidsByLocalIds(localIds),
      this.model.getBoxes(localIds),
    ]);
    return globalIds.flatMap((globalId, index) => {
      const { min, max } = boxes[index];
      return globalId
        ? [{ modelId: this.id, globalId, min: min.toArray(), max: max.toArray() }]
        : [];
    });
  }
}
