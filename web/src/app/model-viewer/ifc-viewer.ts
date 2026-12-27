import { Injectable, computed, signal } from '@angular/core';
import { Box3, Vector3 } from 'three';
import type { ElementRef } from '../selection/element-ref';
import type { Appearance } from './appearance';
import { isFar } from './engine/model-distance';
import { hideSpaces } from './engine/model-items';
import { OpenModel } from './engine/open-model';
import { ViewerScene } from './engine/viewer-scene';
import type { Projection } from './projection';
import { Section, sectionBounds } from './tools/section';
import type { ViewDirection } from './view-direction';
import type { ModelPlacement, Point, ViewerFile } from './viewer-model';

@Injectable()
export class IfcViewer {
  private scene?: ViewerScene;
  private opened: readonly OpenModel[] = [];
  private building = new Box3();
  private readonly aborter = new AbortController();
  private readonly currentProjection = signal<Projection>(() => null);
  private readonly sectionable = signal(new Box3());

  readonly projection = this.currentProjection.asReadonly();
  readonly sectionSize = computed<Point>(() => this.sectionable().getSize(new Vector3()).toArray());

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
    const scene = new ViewerScene(container, (projection) =>
      this.currentProjection.set(projection),
    );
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

    this.building = await this.framedBounds();
    if (signal.aborted) return;
    this.updateSectionable();
    await scene.lookAt(this.building, from);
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

  async measurablePoint(clientX: number, clientY: number): Promise<Point | null> {
    return this.scene?.measurablePoint(this.visibleModels, clientX, clientY) ?? null;
  }

  async cut(section: Section | null): Promise<void> {
    await this.scene?.cut(this.sectionable(), section);
  }

  async lookFrom(direction: ViewDirection): Promise<void> {
    await this.scene?.lookAt(this.building, direction);
  }

  async orbit(azimuth: number, polar: number): Promise<void> {
    await this.scene?.orbit(azimuth, polar);
  }

  async zoom(amount: number): Promise<void> {
    await this.scene?.zoom(amount);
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
    this.updateSectionable();
    await this.scene?.refresh();
  }

  async placement(): Promise<ModelPlacement> {
    const elements = await Promise.all(this.opened.map((model) => model.placedElements()));
    return { elements: elements.flat(), farFromFirst: this.farFromFirst().map(({ id }) => id) };
  }

  async photograph(): Promise<Blob | null> {
    return this.scene?.photograph() ?? null;
  }

  dispose(): void {
    this.aborter.abort();
    this.scene?.dispose();
    this.scene = undefined;
    this.opened = [];
  }

  private updateSectionable(): void {
    this.sectionable.set(sectionBounds(this.building, this.visibleBounds));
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
