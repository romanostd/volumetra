import { Injectable } from '@angular/core';
import { Box3 } from 'three';
import type { ElementRef } from '../selection/element-ref';
import type { Appearance } from './appearance';
import { isFar } from './engine/model-distance';
import { hideSpaces } from './engine/model-items';
import { OpenModel } from './engine/open-model';
import { ViewerScene } from './engine/viewer-scene';
import type { ViewDirection } from './view-direction';
import type { ModelPlacement, ViewerFile } from './viewer-model';

@Injectable()
export class IfcViewer {
  private scene?: ViewerScene;
  private opened: readonly OpenModel[] = [];
  private readonly aborter = new AbortController();

  get visibleModels(): readonly OpenModel[] {
    return this.opened.filter((model) => model.isVisible);
  }

  get visibleBounds(): Box3 {
    return unionOf(this.visibleModels.map((model) => model.box));
  }

  async open(
    container: HTMLElement,
    files: readonly ViewerFile[],
    from: ViewDirection,
  ): Promise<void> {
    const { signal } = this.aborter;
    if (signal.aborted) return;
    const scene = new ViewerScene(container);
    this.scene = scene;

    const opened: OpenModel[] = [];
    for (const { id, fragments } of files) {
      const model = await scene.load(fragments, id);
      if (signal.aborted) return;
      await hideSpaces(model);
      if (signal.aborted) return;
      opened.push(new OpenModel(model, signal));
    }
    this.opened = opened;

    const bounds = await this.framedBounds();
    if (signal.aborted) return;
    await scene.lookAt(bounds, from);
    await scene.refresh();
  }

  async clickableElements(): Promise<ElementRef[]> {
    const byModel = await Promise.all(
      this.visibleModels.map(async (model) =>
        (await model.clickableGlobalIds()).map((globalId) => ({ modelId: model.id, globalId })),
      ),
    );
    return byModel.flat();
  }

  async pick(clientX: number, clientY: number): Promise<ElementRef | null> {
    return this.scene?.pick(this.visibleModels, clientX, clientY) ?? null;
  }

  async show(appearance: Appearance): Promise<void> {
    const selected = idsByModel(appearance.selected);
    const marked = idsByModel(appearance.marked);
    const hidden = idsByModel(appearance.hidden);
    const isolate = appearance.isolate && (await this.isAnyInScene(selected));
    await Promise.all(
      this.opened.map((model) =>
        model.show({
          selected: selected.get(model.id) ?? [],
          marked: marked.get(model.id) ?? [],
          hidden: hidden.get(model.id) ?? [],
          isolate,
        }),
      ),
    );
    await this.scene?.refresh();
  }

  async hideModels(ids: readonly string[]): Promise<void> {
    for (const model of this.opened) model.isVisible = !ids.includes(model.id);
    await this.scene?.refresh();
  }

  async placement(): Promise<ModelPlacement> {
    const elements = await Promise.all(this.opened.map((model) => model.placedElements()));
    return { elements: elements.flat(), farFromFirst: this.farFromFirst().map(({ id }) => id) };
  }

  dispose(): void {
    this.aborter.abort();
    this.scene?.dispose();
    this.scene = undefined;
    this.opened = [];
  }

  private farFromFirst(): OpenModel[] {
    const [first, ...others] = this.opened;
    return others.filter((model) => isFar(first.box, model.box));
  }

  private async framedBounds(): Promise<Box3> {
    const far = this.farFromFirst();
    const near = this.opened.filter((model) => !far.includes(model));
    const buildings = await Promise.all(near.map((model) => model.buildingBounds()));
    const found = buildings.filter((bounds) => bounds !== null);
    return unionOf(found.length ? found : near.map((model) => model.box));
  }

  private async isAnyInScene(byModel: ReadonlyMap<string, readonly string[]>): Promise<boolean> {
    const found = await Promise.all(
      this.opened.map((model) => model.hasAnyInScene(byModel.get(model.id) ?? [])),
    );
    return found.includes(true);
  }
}

function idsByModel(elements: readonly ElementRef[]): ReadonlyMap<string, readonly string[]> {
  const byModel = new Map<string, string[]>();
  for (const { modelId, globalId } of elements) {
    const ids = byModel.get(modelId);
    if (ids) ids.push(globalId);
    else byModel.set(modelId, [globalId]);
  }
  return byModel;
}

function unionOf(boxes: readonly Box3[]): Box3 {
  return boxes.reduce((union, box) => union.union(box), new Box3());
}
