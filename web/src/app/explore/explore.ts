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
  templateUrl: './explore.html',
  styleUrl: './explore.css',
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
