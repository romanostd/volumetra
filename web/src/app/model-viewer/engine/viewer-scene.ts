import {
  type FragmentsModel,
  FragmentsModels,
  type RaycastData,
  type RaycastResult,
} from '@thatopen/fragments';
import { Box3, Matrix4, Vector2, Vector3 } from 'three';
import type { ElementRef } from '../../selection/element-ref';
import { type Projection, projectionOf } from '../projection';
import type { Section } from '../tools/section';
import { SectionCut } from './section-cut';
import type { ViewDirection } from '../view-direction';
import type { Point } from '../viewer-model';
import { frameBounds } from './camera-framing';
import { georeferenceShift } from './georeference';
import type { OpenModel } from './open-model';
import { snappedPoint } from './snapped-point';
import { Stage } from './stage';

export class ViewerScene {
  private readonly fragments = new FragmentsModels(
    new URL('engine/worker.mjs', document.baseURI).href,
  );
  private readonly stage: Stage;
  private readonly sectionCut: SectionCut;
  private base?: FragmentsModel;
  private disposed = false;

  constructor(
    private readonly container: HTMLElement,
    private readonly onViewChange: (projection: Projection) => void,
  ) {
    this.stage = new Stage(container, () => this.viewChanged());
    this.sectionCut = new SectionCut(this.stage);
    this.fragments.models.list.onItemSet.add(({ value: model }) => this.add(model));
  }

  async load(fragmentsFile: Uint8Array, modelId: string): Promise<FragmentsModel> {
    const model = await this.fragments.load(fragmentsFile, { modelId });
    if (this.base) await this.align(this.base, model);
    else this.base = model;
    return model;
  }

  async lookAt(bounds: Box3, from: ViewDirection): Promise<void> {
    const { clientWidth: width, clientHeight: height } = this.container;
    const { position, target } = frameBounds(bounds, from, { width, height });
    await this.stage.controls.setLookAt(...position.toArray(), ...target.toArray());
  }

  async pick(
    models: readonly OpenModel[],
    clientX: number,
    clientY: number,
  ): Promise<ElementRef | null> {
    const hit = await this.nearestHit(models, this.rayAt(clientX, clientY));
    if (!hit) return null;
    const [globalId] = await hit.fragments.getGuidsByLocalIds([hit.localId]);
    return globalId ? { modelId: hit.fragments.modelId, globalId } : null;
  }

  async measurablePoint(
    models: readonly OpenModel[],
    clientX: number,
    clientY: number,
  ): Promise<Point | null> {
    const ray = this.rayAt(clientX, clientY);
    const hit = await this.nearestHit(models, ray);
    if (!hit) return null;
    const eye = this.stage.camera.getWorldPosition(new Vector3());
    const point = await snappedPoint(hit, ray, eye, this.stage.clippingPlanes);
    return point.toArray();
  }

  async cut(bounds: Box3, section: Section | null): Promise<void> {
    if (this.disposed) return;
    this.sectionCut.apply(bounds, section);
    await this.refresh();
  }

  async orbit(azimuth: number, polar: number): Promise<void> {
    await this.stage.controls.rotate(azimuth, polar, true);
  }

  async zoom(amount: number): Promise<void> {
    const { controls } = this.stage;
    await controls.dolly(controls.distance * amount, true);
  }

  async refresh(): Promise<void> {
    if (!this.disposed) await this.stage.redrawWhile(this.fragments.update(true));
  }

  photograph(): Promise<Blob | null> {
    return this.stage.photograph();
  }

  private add(model: FragmentsModel): void {
    model.useCamera(this.stage.camera);
    model.useClippingPlanes(this.stage.clippingPlanes);
    model.onViewUpdated.add(this.stage.redraw);
    model.tiles.onItemSet.add(this.stage.redraw);
    this.stage.scene.add(model.object);
  }

  private viewChanged(): void {
    if (this.disposed) return;
    void this.fragments.update();
    this.publishProjection();
  }

  private publishProjection(): void {
    const { camera } = this.stage;
    camera.updateMatrixWorld();
    const { clientWidth, clientHeight } = this.container;
    this.onViewChange(projectionOf(camera, clientWidth, clientHeight));
  }

  private rayAt(clientX: number, clientY: number): RaycastData {
    return {
      camera: this.stage.camera,
      mouse: new Vector2(clientX, clientY),
      dom: this.stage.canvas,
    };
  }

  private async nearestHit(
    models: readonly OpenModel[],
    ray: RaycastData,
  ): Promise<RaycastResult | null> {
    const hits = await Promise.all(models.map(({ model }) => model.raycast(ray)));
    const eye = this.stage.camera.getWorldPosition(new Vector3());
    const [nearest] = hits
      .filter((hit) => hit !== null)
      .sort((a, b) => a.point.distanceTo(eye) - b.point.distanceTo(eye));
    return nearest ?? null;
  }

  private async align(base: FragmentsModel, model: FragmentsModel): Promise<void> {
    const [baseMap, map] = await Promise.all([base.getCRS(), model.getCRS()]);
    const [x, y, z] = this.fragments.baseCoordinates ?? [0, 0, 0];
    const shift = georeferenceShift(baseMap, map, new Vector3(x, y, z)) ?? new Matrix4();
    model.object.applyMatrix4(shift);
    model.object.updateMatrixWorld(true);
  }

  dispose(): void {
    this.disposed = true;
    void this.fragments.dispose();
    this.stage.dispose();
  }
}
