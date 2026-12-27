import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { I18n } from '../i18n/i18n';
import { isAdding } from '../selection/is-adding';
import { Appearance } from './appearance';
import { IfcViewer } from './ifc-viewer';
import type { ScreenPoint } from './projection';
import { keyboardAction } from './tools/keyboard-pointer';
import { MeasurementOverlay } from './tools/measurement-overlay';
import { MeasurementPanel } from './tools/measurement-panel';
import { SectionPanel } from './tools/section-panel';
import { ViewerTools } from './tools/viewer-tools';
import { ViewDirection } from './view-direction';
import { ElementPick, ModelPlacement, ViewerFile, ViewerModel } from './viewer-model';

const DRAG_TOLERANCE_PX = 4;

@Component({
  selector: 'app-model-viewer',
  imports: [MeasurementOverlay, MeasurementPanel, SectionPanel],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [IfcViewer],
  templateUrl: './model-viewer.html',
  styleUrl: './model-viewer.css',
  host: { '[attr.data-state]': 'state()' },
})
export class ModelViewer {
  readonly models = input.required<readonly ViewerModel[]>();
  readonly hiddenModels = input<readonly string[]>([]);
  readonly from = input.required<ViewDirection>();
  readonly appearance = input.required<Appearance>();
  readonly picked = output<ElementPick>();
  readonly placed = output<ModelPlacement>();
  readonly photographed = output<Blob>();

  protected readonly i18n = inject(I18n);
  protected readonly state = signal<'loading' | 'ready' | 'error'>('loading');

  protected readonly tools = inject(ViewerTools);
  protected readonly viewer = inject(IfcViewer);
  protected readonly crosshair = signal<ScreenPoint | null>(null);
  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly aborter = new AbortController();
  private pressedAt = { x: 0, y: 0 };

  constructor() {
    afterNextRender(() => void this.open());
    effect(() => {
      const appearance = this.appearance();
      if (this.state() === 'ready') void this.viewer.show(appearance);
    });
    effect(() => {
      const hidden = this.hiddenModels();
      if (this.state() === 'ready') void this.viewer.hideModels(hidden);
    });
    effect(() => {
      const section = this.tools.section();
      this.viewer.sectionSize();
      if (this.state() === 'ready') void this.viewer.cut(section);
    });
    inject(DestroyRef).onDestroy(() => {
      this.aborter.abort();
      this.viewer.dispose();
    });
  }

  async resetView(): Promise<void> {
    await this.viewer.lookFrom(this.from());
  }

  protected press({ clientX, clientY }: PointerEvent): void {
    this.pressedAt = { x: clientX, y: clientY };
    this.crosshair.set(null);
  }

  protected async pick(event: MouseEvent): Promise<void> {
    const { clientX, clientY } = event;
    if (this.state() !== 'ready' || this.wasDragged(clientX, clientY)) return;
    await this.choose(clientX, clientY, isAdding(event));
  }

  protected async useKeyboard(event: KeyboardEvent): Promise<void> {
    if (this.state() !== 'ready') return;
    const { left, top, width, height } = this.canvas().nativeElement.getBoundingClientRect();
    const from = this.crosshair() ?? { x: width / 2, y: height / 2 };
    const action = keyboardAction(event, from, width, height);
    if (!action) return;
    event.preventDefault();
    this.crosshair.set(action.kind === 'move' ? action.to : from);
    switch (action.kind) {
      case 'orbit':
        return this.viewer.orbit(action.azimuth, action.polar);
      case 'zoom':
        return this.viewer.zoom(action.amount);
      case 'press':
        return this.choose(left + from.x, top + from.y, action.adding);
      case 'cancel':
        return this.tools.cancel();
    }
  }

  private async choose(clientX: number, clientY: number, adding: boolean): Promise<void> {
    if (this.tools.measuring()) {
      const point = await this.viewer.measurablePoint(clientX, clientY);
      if (point && !this.aborter.signal.aborted) this.tools.addPoint(point);
      return;
    }
    const element = await this.viewer.pick(clientX, clientY);
    if (!this.aborter.signal.aborted) this.picked.emit({ element, adding });
  }

  private wasDragged(x: number, y: number): boolean {
    return Math.hypot(x - this.pressedAt.x, y - this.pressedAt.y) > DRAG_TOLERANCE_PX;
  }

  private async open(): Promise<void> {
    try {
      const files = await Promise.all(this.models().map((model) => this.download(model)));
      await this.viewer.open(this.canvas().nativeElement, files, this.from());
      await this.viewer.show(this.appearance());
      if (this.aborter.signal.aborted) return;
      this.state.set('ready');
      const photo = await this.viewer.photograph();
      if (this.aborter.signal.aborted) return;
      if (photo) this.photographed.emit(photo);
      if (files.length === 1) return;
      const placement = await this.viewer.placement();
      if (!this.aborter.signal.aborted) this.placed.emit(placement);
    } catch (error) {
      if (this.aborter.signal.aborted) return;
      console.error(error);
      this.state.set('error');
    }
  }

  private async download({ id, url }: ViewerModel): Promise<ViewerFile> {
    const response = await fetch(url, { signal: this.aborter.signal });
    if (!response.ok) throw new Error(`Modelo indisponível: HTTP ${response.status}`);
    return { id, fragments: new Uint8Array(await response.arrayBuffer()) };
  }
}
