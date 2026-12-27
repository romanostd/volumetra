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
import { ViewDirection } from './view-direction';
import { ElementPick, ModelPlacement, ViewerFile, ViewerModel } from './viewer-model';

const DRAG_TOLERANCE_PX = 4;

@Component({
  selector: 'app-model-viewer',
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

  protected readonly i18n = inject(I18n);
  protected readonly state = signal<'loading' | 'ready' | 'error'>('loading');

  private readonly viewer = inject(IfcViewer);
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
    inject(DestroyRef).onDestroy(() => {
      this.aborter.abort();
      this.viewer.dispose();
    });
  }

  protected press({ clientX, clientY }: PointerEvent): void {
    this.pressedAt = { x: clientX, y: clientY };
  }

  protected async pick(event: MouseEvent): Promise<void> {
    const { clientX, clientY } = event;
    if (this.state() !== 'ready' || this.wasDragged(clientX, clientY)) return;
    const element = await this.viewer.pick(clientX, clientY);
    if (!this.aborter.signal.aborted) this.picked.emit({ element, adding: isAdding(event) });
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
