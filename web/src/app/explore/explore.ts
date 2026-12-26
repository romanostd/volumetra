import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BuildingElement } from '../examples/building-element';
import { exampleFile, findExample } from '../examples/examples';
import { I18n } from '../i18n/i18n';
import { ModelWorkspace } from './model-workspace';

@Component({
  selector: 'app-explore',
  imports: [ModelWorkspace, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './explore.css',
  template: `
    @let text = i18n.messages();
    @if (example(); as current) {
      <main>
        <app-model-workspace
          [heading]="text.examples[current.id].name"
          [coverage]="{ withQuantity: current.withQuantity, total: current.elements }"
          [modelUrl]="modelUrl()"
          [from]="current.viewFrom"
          [elements]="elements.hasValue() ? elements.value() : undefined"
          [roof]="current.roof"
          [startsWithoutRoof]="current.startsWithoutRoof"
          [outOfTheWay]="current.outOfTheWay"
        >
          @if (elements.error()) {
            <div class="failure">
              <p role="alert">{{ text.list.error }}</p>
              <button type="button" (click)="elements.reload()">{{ text.viewer.retry }}</button>
            </div>
          } @else if (!elements.hasValue()) {
            <p class="failure" role="status">{{ text.list.loading }}</p>
          }
          <p credit>
            {{ text.explore.model }}: {{ current.credit }},
            <a [href]="current.license.url">{{ current.license.name }}</a>,
            {{ text.explore.converted }}.
          </p>
        </app-model-workspace>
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
    return example ? exampleFile(example.id, 'model.frag') : null;
  });
  protected readonly elements = httpResource<BuildingElement[]>(() => {
    const example = this.example();
    return example && exampleFile(example.id, 'elements.json');
  });
}
