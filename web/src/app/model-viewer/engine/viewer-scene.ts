import * as OBC from '@thatopen/components';
import type { FragmentsModel } from '@thatopen/fragments';
import { Box3, Color, Vector2 } from 'three';
import type { ViewDirection } from '../view-direction';
import { frameBounds } from './camera-framing';

const BACKGROUND = '#dfe6e2';

export class ViewerScene {
  private readonly components = new OBC.Components();
  private readonly world = this.components
    .get(OBC.Worlds)
    .create<OBC.SimpleScene, OBC.SimpleCamera, OBC.SimpleRenderer>();
  private readonly fragments = this.components.get(OBC.FragmentsManager);
  private readonly renderer: OBC.SimpleRenderer;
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
      this.world.scene.three.add(model.object);
    });
  }

  load(fragmentsFile: Uint8Array, modelId: string): Promise<FragmentsModel> {
    return this.fragments.core.load(fragmentsFile, { modelId });
  }

  async lookAt(bounds: Box3, from: ViewDirection): Promise<void> {
    const { clientWidth: width, clientHeight: height } = this.container;
    const { position, target } = frameBounds(bounds, from, { width, height });
    await this.world.camera.controls.setLookAt(...position.toArray(), ...target.toArray());
  }

  async pick(model: FragmentsModel, clientX: number, clientY: number): Promise<string | null> {
    const hit = await model.raycast({
      camera: this.world.camera.three,
      mouse: new Vector2(clientX, clientY),
      dom: this.renderer.three.domElement,
    });
    if (!hit) return null;
    const [globalId] = await model.getGuidsByLocalIds([hit.localId]);
    return globalId;
  }

  async refresh(): Promise<void> {
    if (!this.disposed) await this.fragments.core.update(true);
  }

  dispose(): void {
    this.disposed = true;
    this.components.dispose();
  }
}
