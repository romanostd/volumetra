import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { exampleFile, findExample } from '../examples/examples';
import { Budget } from '../budget/budget';
import { I18n } from '../i18n/i18n';
import { ModelTakeoff } from '../takeoff/takeoff';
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
          [modelUrl]="modelUrl()"
          [from]="current.viewFrom"
          [takeoff]="takeoff.hasValue() ? takeoff.value() : undefined"
          [budget]="budget.hasValue() ? budget.value() : undefined"
          [roof]="current.roof"
          [startsWithoutRoof]="current.startsWithoutRoof"
          [outOfTheWay]="current.outOfTheWay"
        >
          @if (takeoff.error()) {
            <div class="failure">
              <p role="alert">{{ text.takeoff.error }}</p>
              <button type="button" (click)="takeoff.reload()">{{ text.viewer.retry }}</button>
            </div>
          } @else if (!takeoff.hasValue()) {
            <p class="failure" role="status">{{ text.takeoff.loading }}</p>
          }
          <p budget-note>
            {{ text.budget.exampleNote }}
            <a routerLink="/upload">{{ text.home.upload }}</a>
          </p>
          <div instead-of-budget>
            @if (budget.error()) {
              <p role="alert">{{ text.budget.error }}</p>
              <button type="button" (click)="budget.reload()">{{ text.viewer.retry }}</button>
            } @else if (!budget.hasValue()) {
              <p role="status">{{ text.budget.loading }}</p>
            }
          </div>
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
  protected readonly takeoff = httpResource<ModelTakeoff>(() => {
    const example = this.example();
    return example && exampleFile(example.id, 'takeoff.json');
  });
  protected readonly budget = httpResource<Budget>(() => {
    const example = this.example();
    return example && exampleFile(example.id, 'budget.json');
  });
}
