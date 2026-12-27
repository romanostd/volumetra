import { Injectable } from '@angular/core';
import type { FragmentsModel } from '@thatopen/fragments';
import type { Appearance } from './appearance';
import { buildingBounds, hideSpaces, visibleGlobalIds } from './engine/model-items';
import { ModelPainter } from './engine/model-painter';
import { ViewerScene } from './engine/viewer-scene';
import type { ViewDirection } from './view-direction';

interface OpenModel {
  model: FragmentsModel;
  painter: ModelPainter;
}

@Injectable()
export class IfcViewer {
  private scene?: ViewerScene;
  private opened?: OpenModel;
  private readonly aborter = new AbortController();

  async open(
    container: HTMLElement,
    fragmentsFile: Uint8Array,
    from: ViewDirection,
  ): Promise<void> {
    const { signal } = this.aborter;
    if (signal.aborted) return;
    const scene = new ViewerScene(container);
    this.scene = scene;

    const model = await scene.load(fragmentsFile, 'model');
    if (signal.aborted) return;
    await hideSpaces(model);
    if (signal.aborted) return;
    this.opened = { model, painter: new ModelPainter(model, signal) };

    const bounds = await buildingBounds(model);
    if (signal.aborted) return;
    await scene.lookAt(bounds, from);
    await scene.refresh();
  }

  async clickableGlobalIds(): Promise<string[]> {
    return this.opened ? visibleGlobalIds(this.opened.model) : [];
  }

  async pick(clientX: number, clientY: number): Promise<string | null> {
    if (!this.scene || !this.opened) return null;
    return this.scene.pick(this.opened.model, clientX, clientY);
  }

  async show(appearance: Appearance): Promise<void> {
    await this.opened?.painter.show(appearance);
    await this.scene?.refresh();
  }

  dispose(): void {
    this.aborter.abort();
    this.scene?.dispose();
    this.scene = undefined;
    this.opened = undefined;
  }
}
