import { httpResource } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  resource,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ModelWorkspace } from '../explore/model-workspace';
import { I18n } from '../i18n/i18n';
import { ModelTakeoff } from '../takeoff/takeoff';
import { ImportsApi } from './imports-api';
import { LocalModels } from './local-models';

@Component({
  selector: 'app-imported-model',
  imports: [ModelWorkspace, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './imported-model.css',
  template: `
    @let text = i18n.messages();
    @if (notFound()) {
      <main class="unknown">
        <h1>{{ text.imported.unknown }}</h1>
        <p>{{ text.imported.unknownReason }}</p>
        <a routerLink="/upload">{{ text.imported.uploadAnother }}</a>
      </main>
    } @else {
      <main>
        <app-model-workspace
          [heading]="view()?.fileName ?? text.imported.opening"
          [modelUrl]="modelUrl()"
          [takeoff]="takeoff.hasValue() ? takeoff.value() : undefined"
        >
          <div instead-of-model class="instead">
            @if (model.error()) {
              <p role="alert">{{ text.imported.conversionFailed }}</p>
            } @else if (model.isLoading()) {
              <p role="status">{{ text.imported.converting }}</p>
            } @else {
              <p>{{ text.imported.notHere }}</p>
            }
          </div>
          @if (view(); as current) {
            @switch (current.status) {
              @case ('Queued') {
                <p class="state" role="status">{{ text.imported.queued }}</p>
              }
              @case ('Processing') {
                <div class="state">
                  <label for="reading">{{ text.imported.reading }}</label>
                  <progress id="reading" max="100" [value]="current.progress"></progress>
                </div>
              }
              @case ('Failed') {
                <div class="state" role="alert">
                  <p>{{ text.imported.failures[current.failure ?? 'Unreadable'] }}</p>
                  <a routerLink="/upload">{{ text.imported.uploadAnother }}</a>
                </div>
              }
              @case ('Completed') {
                @if (current.outdated) {
                  <div class="state">
                    <p>{{ text.imported.outdated }}</p>
                    <a routerLink="/upload">{{ text.imported.uploadAnother }}</a>
                  </div>
                } @else {
                  @if (current.problems) {
                    <p class="state problems">
                      {{ text.imported.problems(i18n.number(current.problems)) }}
                    </p>
                  }
                  @if (takeoff.error()) {
                    <div class="state">
                      <p role="alert">{{ text.takeoff.error }}</p>
                      <button type="button" (click)="takeoff.reload()">
                        {{ text.viewer.retry }}
                      </button>
                    </div>
                  } @else if (!takeoff.hasValue()) {
                    <p class="state" role="status">{{ text.takeoff.loading }}</p>
                  } @else if (!takeoff.value().elements.length) {
                    <p class="state">{{ text.imported.noElements }}</p>
                  }
                }
              }
            }
          } @else {
            <p class="state" role="status">{{ text.upload.waking }}</p>
          }
          @if (view(); as current) {
            <p credit>{{ text.imported.expires(i18n.dateTime(current.expiresAt)) }}</p>
          }
        </app-model-workspace>
      </main>
    }
  `,
})
export class ImportedModel {
  readonly id = input.required<string>();

  protected readonly i18n = inject(I18n);
  private readonly api = inject(ImportsApi);
  private readonly localModels = inject(LocalModels);

  private readonly progress = rxResource({
    params: () => this.id(),
    stream: ({ params }) => this.api.follow(params),
  });
  protected readonly view = computed(() =>
    this.progress.hasValue() ? this.progress.value() : undefined,
  );
  /** Falta de resposta é repetida até voltar; o erro que chega aqui é a recusa da API. */
  protected readonly notFound = computed(() => this.progress.error() !== undefined);

  protected readonly model = resource({
    params: () => this.id(),
    loader: ({ params, abortSignal }) => this.localModels.open(params, abortSignal),
  });
  protected readonly modelUrl = computed(() => {
    const model = this.model.hasValue() ? this.model.value() : null;
    return model && URL.createObjectURL(model);
  });

  private readonly isReadable = computed(() => {
    const view = this.view();
    return view?.status === 'Completed' && !view.outdated;
  });
  protected readonly takeoff = httpResource<ModelTakeoff>(() =>
    this.isReadable() ? this.api.takeoff(this.id()) : undefined,
  );
  constructor() {
    effect((onCleanup) => {
      const url = this.modelUrl();
      onCleanup(() => url && URL.revokeObjectURL(url));
    });
  }
}
