import * as OBC from '@thatopen/components';
import type { FragmentsModel, RaycastData, RaycastResult } from '@thatopen/fragments';
import { Box3, Color, Matrix4, Vector2, Vector3 } from 'three';
import type { ElementRef } from '../../selection/element-ref';
import { type Projection, projectionOf } from '../projection';
import type { Section } from '../tools/section';
import { SectionCut } from '../tools/section-cut';
import type { ViewDirection } from '../view-direction';
import type { Point } from '../viewer-model';
import { frameBounds } from './camera-framing';
import { georeferenceShift } from './georeference';
import type { OpenModel } from './open-model';
import { snappedPoint } from './snapped-point';

const BACKGROUND = '#dfe6e2';

export class ViewerScene {
  private readonly components = new OBC.Components();
  private readonly world = this.components
    .get(OBC.Worlds)
    .create<OBC.SimpleScene, OBC.SimpleCamera, OBC.SimpleRenderer>();
  private readonly fragments = this.components.get(OBC.FragmentsManager);
  private readonly renderer: OBC.SimpleRenderer;
  private readonly sectionCut: SectionCut;
  private base?: FragmentsModel;
  private disposed = false;

  constructor(
    private readonly container: HTMLElement,
    private readonly onViewChange: (projection: Projection) => void,
  ) {
    this.renderer = new OBC.SimpleRenderer(this.components, container);
    this.sectionCut = new SectionCut(this.renderer);
    this.world.scene = new OBC.SimpleScene(this.components);
    this.world.renderer = this.renderer;
    this.world.camera = new OBC.SimpleCamera(this.components);
    this.world.scene.setup();
    this.world.scene.three.background = new Color(BACKGROUND);
    this.components.init();

    this.fragments.init(new URL('engine/worker.mjs', document.baseURI).href);
    this.world.camera.controls.addEventListener('update', () => {
      if (this.disposed) return;
      void this.fragments.core.update();
      this.publishProjection();
    });
    this.world.camera.onAspectUpdated.add(() => this.publishProjection());
    this.fragments.list.onItemSet.add(({ value: model }) => {
      model.useCamera(this.world.camera.three);
      model.useClippingPlanes(this.renderer.clippingPlanes);
      this.world.scene.three.add(model.object);
    });
  }

  async load(fragmentsFile: Uint8Array, modelId: string): Promise<FragmentsModel> {
    const model = await this.fragments.core.load(fragmentsFile, { modelId });
    if (this.base) await this.align(this.base, model);
    else this.base = model;
    return model;
  }

  async lookAt(bounds: Box3, from: ViewDirection): Promise<void> {
    const { clientWidth: width, clientHeight: height } = this.container;
    const { position, target } = frameBounds(bounds, from, { width, height });
    await this.world.camera.controls.setLookAt(...position.toArray(), ...target.toArray());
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
    const eye = this.world.camera.three.getWorldPosition(new Vector3());
    const point = await snappedPoint(hit, ray, eye, this.renderer.clippingPlanes);
    return point.toArray();
  }

  async cut(bounds: Box3, section: Section | null): Promise<void> {
    if (this.disposed) return;
    this.sectionCut.apply(bounds, section);
    await this.refresh();
  }

  async orbit(azimuth: number, polar: number): Promise<void> {
    await this.world.camera.controls.rotate(azimuth, polar, true);
  }

  async zoom(amount: number): Promise<void> {
    const { controls } = this.world.camera;
    await controls.dolly(controls.distance * amount, true);
  }

  async refresh(): Promise<void> {
    if (!this.disposed) await this.fragments.core.update(true);
  }

  private publishProjection(): void {
    if (this.disposed) return;
    const { three: camera } = this.world.camera;
    camera.updateMatrixWorld();
    const { clientWidth, clientHeight } = this.container;
    this.onViewChange(projectionOf(camera, clientWidth, clientHeight));
  }

  private rayAt(clientX: number, clientY: number): RaycastData {
    return {
      camera: this.world.camera.three,
      mouse: new Vector2(clientX, clientY),
      dom: this.renderer.three.domElement,
    };
  }

  private async nearestHit(
    models: readonly OpenModel[],
    ray: RaycastData,
  ): Promise<RaycastResult | null> {
    const hits = await Promise.all(models.map(({ model }) => model.raycast(ray)));
    const eye = this.world.camera.three.getWorldPosition(new Vector3());
    const [nearest] = hits
      .filter((hit) => hit !== null)
      .sort((a, b) => a.point.distanceTo(eye) - b.point.distanceTo(eye));
    return nearest ?? null;
  }

  private async align(base: FragmentsModel, model: FragmentsModel): Promise<void> {
    const [baseMap, map] = await Promise.all([base.getCRS(), model.getCRS()]);
    const [x, y, z] = this.fragments.core.baseCoordinates ?? [0, 0, 0];
    const shift = georeferenceShift(baseMap, map, new Vector3(x, y, z)) ?? new Matrix4();
    model.object.applyMatrix4(shift);
    model.object.updateMatrixWorld(true);
  }

  dispose(): void {
    this.disposed = true;
    this.sectionCut.dispose();
    this.components.dispose();
  }
}
