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
import { Appearance } from './appearance';
import { IfcViewer } from './ifc-viewer';
import { ViewDirection } from './view-direction';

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
  readonly modelUrl = input.required<string>();
  readonly from = input.required<ViewDirection>();
  readonly appearance = input.required<Appearance>();
  readonly picked = output<string | null>();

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
    inject(DestroyRef).onDestroy(() => {
      this.aborter.abort();
      this.viewer.dispose();
    });
  }

  protected press({ clientX, clientY }: PointerEvent): void {
    this.pressedAt = { x: clientX, y: clientY };
  }

  protected async pick({ clientX, clientY }: MouseEvent): Promise<void> {
    if (this.state() !== 'ready' || this.wasDragged(clientX, clientY)) return;
    const id = await this.viewer.pick(clientX, clientY);
    if (!this.aborter.signal.aborted) this.picked.emit(id);
  }

  private wasDragged(x: number, y: number): boolean {
    return Math.hypot(x - this.pressedAt.x, y - this.pressedAt.y) > DRAG_TOLERANCE_PX;
  }

  private async open(): Promise<void> {
    try {
      const response = await fetch(this.modelUrl(), { signal: this.aborter.signal });
      if (!response.ok) throw new Error(`Modelo indisponível: HTTP ${response.status}`);
      const fragments = new Uint8Array(await response.arrayBuffer());
      await this.viewer.open(this.canvas().nativeElement, fragments, this.from());
      await this.viewer.show(this.appearance());
      if (!this.aborter.signal.aborted) this.state.set('ready');
    } catch (error) {
      if (this.aborter.signal.aborted) return;
      console.error(error);
      this.state.set('error');
    }
  }
}
