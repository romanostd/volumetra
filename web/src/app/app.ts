import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { apiUrl } from './api-url';
import { ElementPanel } from './element-panel/element-panel';
import { ModelViewer } from './model-viewer/model-viewer';

@Component({
  selector: 'app-root',
  imports: [ElementPanel, ModelViewer],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './app.css',
  template: `
    <header>
      <h1>Volumetra</h1>
      <button type="button" (click)="toggleModel()">
        {{ modelOpen() ? 'Fechar modelo' : 'Abrir modelo' }}
      </button>
    </header>
    <main>
      <section aria-label="Modelo 3D">
        @if (modelOpen()) {
          @defer (on immediate) {
            <app-model-viewer [modelUrl]="modelUrl" [(selectedId)]="selectedId" />
          } @placeholder {
            <p>Carregando o visualizador…</p>
          } @error {
            <p role="alert">Não foi possível carregar o visualizador.</p>
          }
        }
      </section>
      <app-element-panel [globalId]="selectedId()" />
    </main>
  `,
})
export class App {
  protected readonly modelUrl = apiUrl('/api/model');
  protected readonly modelOpen = signal(true);
  protected readonly selectedId = signal<string | null>(null);

  protected toggleModel(): void {
    this.modelOpen.update((open) => !open);
    this.selectedId.set(null);
  }
}
