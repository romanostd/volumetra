import { Injectable } from '@angular/core';
import * as OBC from '@thatopen/components';
import { FragmentsModel, MaterialDefinition, RenderedFaces } from '@thatopen/fragments';
import { Color, Vector2 } from 'three';

type World = OBC.SimpleWorld<OBC.SimpleScene, OBC.SimpleCamera, OBC.SimpleRenderer>;

const SELECTED = paint('#e8590c');
const MARKED = paint('#7048c8');

export interface Appearance {
  selected: readonly string[];
  /** Esmaece o resto, para achar o elemento mesmo dentro da construção. */
  isolate: boolean;
  marked: readonly string[];
  hidden: readonly string[];
}

/** Direção de onde a câmera olha a construção ao abrir. */
export type ViewDirection = readonly [x: number, y: number, z: number];

/** Único ponto que conhece a That Open Engine. Cada instância abre um modelo e termina no dispose. */
@Injectable()
export class IfcViewer {
  private components?: OBC.Components;
  private world?: World;
  private model?: FragmentsModel;
  private painting: Promise<void> = Promise.resolve();
  private hiddenIds: number[] = [];
  private readonly aborter = new AbortController();

  async open(
    container: HTMLElement,
    fragmentsFile: Uint8Array,
    from: ViewDirection,
  ): Promise<void> {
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
    world.scene.three.background = new Color('#dfe6e2');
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
    await this.frame(world, model, container, from);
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

  /** Em fila, porque cada passo é assíncrono e dois cliques seguidos se misturariam. */
  show(appearance: Appearance): Promise<void> {
    this.painting = this.painting.then(() => this.apply(appearance));
    return this.painting;
  }

  dispose(): void {
    this.aborter.abort();
    this.components?.dispose();
    this.components = undefined;
    this.world = undefined;
    this.model = undefined;
  }

  private async apply({ selected, isolate, marked, hidden }: Appearance): Promise<void> {
    const { model, components } = this;
    if (!model || !components) return;
    const [selectedIds, markedIds, hiddenIds] = await Promise.all([
      this.selectionIds(model, selected),
      this.localIds(model, marked),
      this.localIds(model, hidden),
    ]);
    if (this.hiddenIds.length) await model.setVisible(this.hiddenIds, true);
    if (hiddenIds.length) await model.setVisible(hiddenIds, false);
    this.hiddenIds = hiddenIds;
    await model.resetHighlight();
    if (markedIds.length) await model.highlight(markedIds, MARKED);
    if (selectedIds.length) await model.highlight(selectedIds, SELECTED);
    if (this.aborter.signal.aborted) return;
    if (isolate && selectedIds.length) await model.setGhostItems(selectedIds, true);
    else model.clearGhost();
    if (!this.aborter.signal.aborted) await components.get(OBC.FragmentsManager).core.update(true);
  }

  /** Um conjunto, como o telhado, não tem geometria: quem aparece são as partes. */
  private async selectionIds(
    model: FragmentsModel,
    globalIds: readonly string[],
  ): Promise<number[]> {
    const ids = await this.localIds(model, globalIds);
    if (!ids.length) return [];
    // O terreno tem geometria própria, e a construção inteira é filha dele.
    const withGeometry = new Set(await model.getItemsIdsWithGeometry());
    const wholes = ids.filter((id) => !withGeometry.has(id));
    const parts = wholes.length ? await model.getItemsChildren(wholes) : [];
    return [...ids.filter((id) => withGeometry.has(id)), ...parts];
  }

  private async localIds(model: FragmentsModel, globalIds: readonly string[]): Promise<number[]> {
    if (!globalIds.length) return [];
    const ids = await model.getLocalIdsByGuids([...globalIds]);
    return ids.filter((id) => id !== null);
  }

  private async frame(
    world: World,
    model: FragmentsModel,
    container: HTMLElement,
    from: ViewDirection,
  ): Promise<void> {
    // As janelas dizem onde está a construção: terreno, vizinhos e marcos não têm nenhuma.
    let min = model.box.min;
    let max = model.box.max;
    for (const category of [/^IFCWINDOW$/, /^IFC(WALL|WALLSTANDARDCASE)$/]) {
      const ids = Object.values(await model.getItemsOfCategories([category])).flat();
      if (!ids.length) continue;
      ({ min, max } = await model.getMergedBox(ids));
      break;
    }
    if (this.aborter.signal.aborted) return;

    // Numa tela em pé, a largura é que limita o que cabe.
    const { clientWidth, clientHeight } = container;
    const size = max.distanceTo(min) * Math.max(1, (1.2 * clientHeight) / clientWidth);
    const target = min.clone().add(max).multiplyScalar(0.5);
    await world.camera.controls.setLookAt(
      target.x + size * from[0],
      target.y + size * from[1],
      target.z + size * from[2],
      target.x,
      target.y,
      target.z,
    );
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
