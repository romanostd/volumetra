import { Injectable } from '@angular/core';
import * as OBC from '@thatopen/components';
import { FragmentsModel, MaterialDefinition, RenderedFaces } from '@thatopen/fragments';
import { Color, Vector2 } from 'three';
import { convertIfc } from './convert-ifc';

type World = OBC.SimpleWorld<OBC.SimpleScene, OBC.SimpleCamera, OBC.SimpleRenderer>;

const HIGHLIGHT: MaterialDefinition = {
  color: new Color('#f2a51a'),
  renderedFaces: RenderedFaces.TWO,
  opacity: 1,
  transparent: false,
};

/** Único ponto que conhece a That Open Engine. Cada instância abre um modelo e termina no dispose. */
@Injectable()
export class IfcViewer {
  private components?: OBC.Components;
  private world?: World;
  private model?: FragmentsModel;
  private readonly aborter = new AbortController();

  async open(container: HTMLElement, ifc: Uint8Array): Promise<void> {
    const fragmentsFile = await convertIfc(ifc, this.aborter.signal);
    if (this.aborter.signal.aborted) return;

    const components = new OBC.Components();
    this.components = components;
    const world = components
      .get(OBC.Worlds)
      .create<OBC.SimpleScene, OBC.SimpleCamera, OBC.SimpleRenderer>();
    this.world = world;
    world.scene = new OBC.SimpleScene(components);
    world.renderer = new OBC.SimpleRenderer(components, container);
    world.camera = new OBC.SimpleCamera(components);
    world.scene.setup();
    world.scene.three.background = new Color('#e3eaeb');
    components.init();

    const fragments = components.get(OBC.FragmentsManager);
    fragments.init(new URL('engine/worker.mjs', document.baseURI).href);
    world.camera.controls.addEventListener('update', () => {
      if (!this.aborter.signal.aborted) void fragments.core.update();
    });

    fragments.list.onItemSet.add(({ value }) => {
      value.useCamera(world.camera.three);
      world.scene.three.add(value.object);
    });
    const model = await fragments.core.load(fragmentsFile, { modelId: 'model' });
    if (this.aborter.signal.aborted) return;

    // Os ambientes envolvem as paredes e receberiam o clique no lugar delas.
    const spaces = await model.getItemsOfCategories([/^IFCSPACE$/]);
    await model.setVisible(Object.values(spaces).flat(), false);
    if (this.aborter.signal.aborted) return;

    this.model = model;
    await this.frame(world, model);
    if (!this.aborter.signal.aborted) await fragments.core.update(true);
  }

  /** GlobalIds de tudo que pode ser clicado. */
  async clickableGlobalIds(): Promise<string[]> {
    if (!this.model) return [];
    const [withGeometry, visible] = await Promise.all([
      this.model.getItemsIdsWithGeometry(),
      this.model.getItemsByVisibility(true),
    ]);
    const visibleIds = new Set(visible);
    const guids = await this.model.getGuidsByLocalIds(
      withGeometry.filter((id) => visibleIds.has(id)),
    );
    return guids.filter((guid) => guid !== null);
  }

  async pick(clientX: number, clientY: number): Promise<string | null> {
    if (!this.model || !this.world?.renderer) return null;
    const hit = await this.model.raycast({
      camera: this.world.camera.three,
      mouse: new Vector2(clientX, clientY),
      dom: this.world.renderer.three.domElement,
    });
    if (!hit) return null;
    const [guid] = await this.model.getGuidsByLocalIds([hit.localId]);
    return guid;
  }

  async highlight(globalId: string | null): Promise<void> {
    const { model, components } = this;
    if (!model || !components) return;
    await model.resetHighlight();
    if (globalId) {
      const ids = await model.getLocalIdsByGuids([globalId]);
      await model.highlight(
        ids.filter((id) => id !== null),
        HIGHLIGHT,
      );
    }
    if (!this.aborter.signal.aborted) await components.get(OBC.FragmentsManager).core.update(true);
  }

  dispose(): void {
    this.aborter.abort();
    this.components?.dispose();
    this.components = undefined;
    this.world = undefined;
    this.model = undefined;
  }

  private async frame(world: World, model: FragmentsModel): Promise<void> {
    const [withGeometry, proxies] = await Promise.all([
      model.getItemsIdsWithGeometry(),
      model.getItemsOfCategories([/^IFCBUILDINGELEMENTPROXY$/]),
    ]);
    // Proxies costumam ser marcos, como o de georreferência, longe da construção.
    const markers = new Set(Object.values(proxies).flat());
    const building = withGeometry.filter((id) => !markers.has(id));
    const { min, max } = building.length ? await model.getMergedBox(building) : model.box;
    if (this.aborter.signal.aborted) return;

    const size = max.distanceTo(min);
    const target = min.clone().add(max).multiplyScalar(0.5);
    await world.camera.controls.setLookAt(
      target.x + size * 0.6,
      target.y + size * 0.4,
      target.z + size * 0.6,
      target.x,
      target.y,
      target.z,
    );
  }
}
