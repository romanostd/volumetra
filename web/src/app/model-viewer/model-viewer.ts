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
import { Appearance, IfcViewer, ViewDirection } from './ifc-viewer';

const DRAG_TOLERANCE_PX = 4;

@Component({
  selector: 'app-model-viewer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [IfcViewer],
  styleUrl: './model-viewer.css',
  template: `
    <!-- Escolher um ponto do 3D exige ponteiro; por teclado, o caminho é a lista de elementos. -->
    <!-- eslint-disable-next-line @angular-eslint/template/click-events-have-key-events, @angular-eslint/template/interactive-supports-focus -->
    <div
      #canvas
      class="canvas"
      (pointerdown)="pressedAt = [$event.clientX, $event.clientY]"
      (click)="pick($event)"
    ></div>
    @switch (state()) {
      @case ('loading') {
        <p role="status">{{ i18n.messages().viewer.loading }}</p>
      }
      @case ('ready') {
        <p class="hint">{{ i18n.messages().viewer.hint }}</p>
      }
      @case ('error') {
        <p role="alert">{{ i18n.messages().viewer.error }}</p>
      }
    }
  `,
  host: { '[attr.data-state]': 'state()' },
})
export class ModelViewer {
  readonly modelUrl = input.required<string>();
  readonly from = input.required<ViewDirection>();
  readonly appearance = input.required<Appearance>();
  readonly picked = output<string | null>();

  protected readonly i18n = inject(I18n);
  protected readonly state = signal<'loading' | 'ready' | 'error'>('loading');
  protected pressedAt = [0, 0];

  private readonly viewer = inject(IfcViewer);
  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly aborter = new AbortController();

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

  protected async pick(event: MouseEvent): Promise<void> {
    const [x, y] = this.pressedAt;
    const dragged = Math.hypot(event.clientX - x, event.clientY - y) > DRAG_TOLERANCE_PX;
    if (dragged || this.state() !== 'ready') return;
    const id = await this.viewer.pick(event.clientX, event.clientY);
    if (!this.aborter.signal.aborted) this.picked.emit(id);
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
