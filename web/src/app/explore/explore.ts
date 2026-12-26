import { httpResource } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { BuildingElement } from '../examples/building-element';
import { exampleFile, findExample } from '../examples/examples';
import { I18n } from '../i18n/i18n';
import { Appearance } from '../model-viewer/ifc-viewer';
import { ModelViewer } from '../model-viewer/model-viewer';
import { ElementList } from './element-list';
import { ElementPanel } from './element-panel';

@Component({
  selector: 'app-explore',
  imports: [ElementList, ElementPanel, ModelViewer, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './explore.css',
  template: `
    @let text = i18n.messages();
    @if (example(); as current) {
      <main>
        <section class="model" [attr.aria-label]="text.viewer.region">
          <app-model-viewer
            [modelUrl]="modelUrl()"
            [from]="current.viewFrom"
            [appearance]="appearance()"
            (picked)="pickInModel($event)"
          />
        </section>
        <section class="data">
          <div class="about">
            <h1>{{ text.examples[current.id].name }}</h1>
            <p>
              {{ text.coverage(i18n.number(current.withQuantity), i18n.number(current.elements)) }}
            </p>
            <label>
              <input
                type="checkbox"
                [checked]="markMissing()"
                (change)="markMissing.set(!markMissing())"
              />
              {{ text.explore.markMissing }}
            </label>
            @if (current.roof.length) {
              <label>
                <input
                  type="checkbox"
                  [checked]="hideRoof()"
                  (change)="hideRoof.set(!hideRoof())"
                />
                {{ text.explore.hideRoof }}
              </label>
            }
          </div>
          @if (elements.hasValue()) {
            <app-element-panel [globalId]="selectedId()" [element]="selected()" />
            <app-element-list
              [elements]="elements.value()"
              [selectedId]="selectedId()"
              (selected)="pickInList($event)"
            />
          } @else if (elements.error()) {
            <div class="failure">
              <p role="alert">{{ text.list.error }}</p>
              <button type="button" (click)="elements.reload()">{{ text.viewer.retry }}</button>
            </div>
          } @else {
            <p class="failure" role="status">{{ text.list.loading }}</p>
          }
          <p class="credit">
            {{ text.explore.model }}: {{ current.credit }},
            <a [href]="current.license.url">{{ current.license.name }}</a>,
            {{ text.explore.converted }}.
          </p>
        </section>
      </main>
    } @else {
      <main class="unknown">
        <h1>{{ text.explore.unknown }}</h1>
        <a routerLink="/">{{ text.explore.back }}</a>
      </main>
    }
  `,
})
export class Explore {
  readonly id = input.required<string>();

  protected readonly i18n = inject(I18n);
  protected readonly example = computed(() => findExample(this.id()));
  protected readonly modelUrl = computed(() => {
    const example = this.example();
    return example ? exampleFile(example.id, 'model.frag') : '';
  });
  protected readonly elements = httpResource<BuildingElement[]>(() => {
    const example = this.example();
    return example && exampleFile(example.id, 'elements.json');
  });

  protected readonly selectedId = signal<string | null>(null);
  protected readonly markMissing = signal(false);
  protected readonly hideRoof = linkedSignal(() => this.example()?.startsWithoutRoof ?? false);
  private readonly isolate = signal(false);

  private readonly byId = computed(
    () =>
      new Map(
        (this.elements.hasValue() ? this.elements.value() : []).map((element) => [
          element.globalId,
          element,
        ]),
      ),
  );
  protected readonly selected = computed(() => this.byId().get(this.selectedId() ?? ''));
  private readonly missingIds = computed(() =>
    [...this.byId().values()]
      .filter((element) => !element.quantities.length)
      .map((element) => element.globalId),
  );
  /** O que a pessoa escolheu aparece, mesmo que seja o telhado. */
  private readonly hiddenIds = computed(() => {
    const example = this.example();
    if (!example) return [];
    return [...example.outOfTheWay, ...(this.hideRoof() ? example.roof : [])].filter(
      (id) => id !== this.selectedId(),
    );
  });
  protected readonly appearance = computed<Appearance>(() => ({
    selected: this.selectedId(),
    isolate: this.isolate(),
    marked: this.markMissing() ? this.missingIds() : [],
    hidden: this.hiddenIds(),
  }));

  protected pickInModel(globalId: string | null): void {
    this.isolate.set(false);
    this.selectedId.set(globalId);
  }

  /** Quem escolhe na lista não sabe onde o elemento está; por isso o resto esmaece. */
  protected pickInList(globalId: string): void {
    this.isolate.set(true);
    this.selectedId.set(globalId);
  }
}
