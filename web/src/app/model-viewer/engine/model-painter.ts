import { type FragmentsModel, type MaterialDefinition, RenderedFaces } from '@thatopen/fragments';
import { Color } from 'three';
import { localIdsOf, paintableIdsOf } from './model-items';

const SELECTED = paint('#e8590c');
const MARKED = paint('#7048c8');

export interface ModelAppearance {
  selected: readonly string[];
  isolate: boolean;
  marked: readonly string[];
  hidden: readonly string[];
}

export class ModelPainter {
  private queue: Promise<void> = Promise.resolve();
  private hiddenIds: number[] = [];

  constructor(
    private readonly model: FragmentsModel,
    private readonly signal: AbortSignal,
  ) {}

  show(appearance: ModelAppearance): Promise<void> {
    this.queue = this.queue.then(() => this.apply(appearance));
    return this.queue;
  }

  private async apply({ selected, isolate, marked, hidden }: ModelAppearance): Promise<void> {
    if (this.signal.aborted) return;
    const [selectedIds, markedIds, hiddenIds] = await Promise.all([
      paintableIdsOf(this.model, selected),
      localIdsOf(this.model, marked),
      localIdsOf(this.model, hidden),
    ]);
    await this.hide(hiddenIds);
    await this.highlight(markedIds, selectedIds);
    if (this.signal.aborted) return;
    if (isolate) await this.model.setGhostItems(selectedIds, true);
    else this.model.clearGhost();
  }

  private async hide(ids: number[]): Promise<void> {
    if (this.hiddenIds.length) await this.model.setVisible(this.hiddenIds, true);
    if (ids.length) await this.model.setVisible(ids, false);
    this.hiddenIds = ids;
  }

  private async highlight(markedIds: number[], selectedIds: number[]): Promise<void> {
    await this.model.resetHighlight();
    if (markedIds.length) await this.model.highlight(markedIds, MARKED);
    if (selectedIds.length) await this.model.highlight(selectedIds, SELECTED);
  }
}

function paint(color: string): MaterialDefinition {
  return {
    color: new Color(color),
    renderedFaces: RenderedFaces.TWO,
    opacity: 1,
    transparent: false,
  };
}
