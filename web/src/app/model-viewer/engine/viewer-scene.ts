import * as OBC from '@thatopen/components';
import type { FragmentsModel } from '@thatopen/fragments';
import { Box3, Color, Matrix4, Vector2, Vector3 } from 'three';
import type { ElementRef } from '../../selection/element-ref';
import type { ViewDirection } from '../view-direction';
import { frameBounds } from './camera-framing';
import { georeferenceShift } from './georeference';
import type { OpenModel } from './open-model';

const BACKGROUND = '#dfe6e2';

export class ViewerScene {
  private readonly components = new OBC.Components();
  private readonly world = this.components
    .get(OBC.Worlds)
    .create<OBC.SimpleScene, OBC.SimpleCamera, OBC.SimpleRenderer>();
  private readonly fragments = this.components.get(OBC.FragmentsManager);
  private readonly renderer: OBC.SimpleRenderer;
  private base?: FragmentsModel;
  private disposed = false;

  constructor(private readonly container: HTMLElement) {
    this.renderer = new OBC.SimpleRenderer(this.components, container);
    this.world.scene = new OBC.SimpleScene(this.components);
    this.world.renderer = this.renderer;
    this.world.camera = new OBC.SimpleCamera(this.components);
    this.world.scene.setup();
    this.world.scene.three.background = new Color(BACKGROUND);
    this.components.init();

    this.fragments.init(new URL('engine/worker.mjs', document.baseURI).href);
    this.world.camera.controls.addEventListener('update', () => {
      if (!this.disposed) void this.fragments.core.update();
    });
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
    const camera = this.world.camera.three;
    const hits = await Promise.all(
      models.map(({ model }) =>
        model.raycast({
          camera,
          mouse: new Vector2(clientX, clientY),
          dom: this.renderer.three.domElement,
        }),
      ),
    );
    const eye = camera.getWorldPosition(new Vector3());
    const [nearest] = hits
      .filter((hit) => hit !== null)
      .sort((a, b) => a.point.distanceTo(eye) - b.point.distanceTo(eye));
    if (!nearest) return null;
    const [globalId] = await nearest.fragments.getGuidsByLocalIds([nearest.localId]);
    return globalId ? { modelId: nearest.fragments.modelId, globalId } : null;
  }

  async refresh(): Promise<void> {
    if (!this.disposed) await this.fragments.core.update(true);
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
    this.components.dispose();
  }
}
