import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  model,
  signal,
  viewChild,
} from '@angular/core';
import { IfcViewer } from './ifc-viewer';

const DRAG_TOLERANCE_PX = 4;

@Component({
  selector: 'app-model-viewer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [IfcViewer],
  styles: `
    :host {
      display: block;
      position: relative;
      height: 100%;
      min-height: 20rem;
    }
    .canvas {
      position: absolute;
      inset: 0;
    }
    p {
      position: absolute;
      margin: 1rem;
    }
  `,
  template: `
    <!-- Escolher um ponto do 3D exige ponteiro; por teclado, o caminho será a tabela do orçamento. -->
    <!-- eslint-disable-next-line @angular-eslint/template/click-events-have-key-events, @angular-eslint/template/interactive-supports-focus -->
    <div
      #canvas
      class="canvas"
      (pointerdown)="pressedAt = [$event.clientX, $event.clientY]"
      (click)="select($event)"
    ></div>
    @switch (state()) {
      @case ('loading') {
        <p role="status">Abrindo o modelo…</p>
      }
      @case ('error') {
        <p role="alert">Não foi possível abrir o modelo.</p>
      }
    }
  `,
  host: { '[attr.data-state]': 'state()' },
})
export class ModelViewer {
  readonly modelUrl = input.required<string>();
  readonly selectedId = model<string | null>(null);

  protected readonly state = signal<'loading' | 'ready' | 'error'>('loading');
  protected pressedAt = [0, 0];

  private readonly viewer = inject(IfcViewer);
  private readonly canvas = viewChild.required<ElementRef<HTMLElement>>('canvas');
  private readonly aborter = new AbortController();

  constructor() {
    afterNextRender(() => void this.open());
    effect(() => {
      const id = this.selectedId();
      if (this.state() === 'ready') void this.viewer.highlight(id);
    });
    inject(DestroyRef).onDestroy(() => {
      this.aborter.abort();
      this.viewer.dispose();
    });
  }

  protected async select(event: MouseEvent): Promise<void> {
    const [x, y] = this.pressedAt;
    const dragged = Math.hypot(event.clientX - x, event.clientY - y) > DRAG_TOLERANCE_PX;
    if (dragged || this.state() !== 'ready') return;
    this.selectedId.set(await this.viewer.pick(event.clientX, event.clientY));
  }

  private async open(): Promise<void> {
    try {
      const response = await fetch(this.modelUrl(), { signal: this.aborter.signal });
      if (!response.ok) throw new Error(`Modelo indisponível: HTTP ${response.status}`);
      const ifc = new Uint8Array(await response.arrayBuffer());
      await this.viewer.open(this.canvas().nativeElement, ifc);
      this.state.set('ready');
    } catch (error) {
      if (this.aborter.signal.aborted) return;
      console.error(error);
      this.state.set('error');
    }
  }
}
