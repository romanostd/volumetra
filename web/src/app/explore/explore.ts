import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { exampleFile, findExample } from '../examples/examples';
import { Budget } from '../budget/budget';
import { BudgetStatus } from '../budget/budget-status';
import { WorkspaceModel } from '../federation/workspace-model';
import { I18n } from '../i18n/i18n';
import { ProjectTakeoff } from '../takeoff/takeoff';
import { ModelWorkspace } from './model-workspace';

@Component({
  selector: 'app-explore',
  imports: [BudgetStatus, ModelWorkspace, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './explore.html',
  styleUrl: './explore.css',
})
export class Explore {
  readonly id = input.required<string>();

  protected readonly i18n = inject(I18n);
  protected readonly example = computed(() => findExample(this.id()));
  protected readonly takeoff = httpResource<ProjectTakeoff>(() => {
    const example = this.example();
    return example && exampleFile(example.id, 'takeoff.json');
  });
  protected readonly budget = httpResource<Budget>(() => {
    const example = this.example();
    return example && exampleFile(example.id, 'budget.json');
  });
  protected readonly project = computed(() =>
    this.takeoff.hasValue() ? this.takeoff.value() : undefined,
  );
  protected readonly models = computed<WorkspaceModel[]>(() => {
    const example = this.example();
    if (!example) return [];
    const { disciplines } = this.i18n.messages().federation;
    return example.models.map((id) => ({
      id,
      name: disciplines[id] ?? id,
      url: exampleFile(example.id, `${id}.frag`),
      takeoff: this.project()?.models.find(({ modelId }) => modelId === id)?.takeoff,
    }));
  });
}
