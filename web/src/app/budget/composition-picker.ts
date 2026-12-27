import { httpResource } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  output,
  signal,
} from '@angular/core';
import { FormField, debounce, form, max, min, required } from '@angular/forms/signals';
import { FederatedLine } from '../federation/workspace-model';
import { I18n } from '../i18n/i18n';
import { BudgetChoice, COUNT, Composition, MeasureOption } from './budget';
import { BudgetsApi } from './budgets-api';

const LARGEST_FACTOR = 100;

@Component({
  selector: 'app-composition-picker',
  imports: [FormField],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './composition-picker.css',
  templateUrl: './composition-picker.html',
})
export class CompositionPicker {
  readonly line = input.required<FederatedLine>();
  readonly reference = input.required<string>();
  readonly confirmed = output<BudgetChoice>();
  readonly canceled = output();

  protected readonly i18n = inject(I18n);
  private readonly api = inject(BudgetsApi);

  private readonly model = signal({ search: '', factor: 1 });
  protected readonly fields = form(this.model, (path) => {
    debounce(path.search, 250);
    required(path.factor);
    min(path.factor, 0.0001);
    max(path.factor, LARGEST_FACTOR);
  });

  private readonly options = computed<MeasureOption[]>(() => [
    ...this.line().totals,
    { name: COUNT, unit: 'un' },
  ]);
  protected readonly units = computed(() => [
    ...new Set(this.options().map((option) => option.unit)),
  ]);
  private readonly search = computed(() => this.model().search);
  protected readonly found = httpResource<Composition[]>(() =>
    this.api.compositions(this.reference(), this.search(), this.units()),
  );
  protected readonly results = linkedSignal<Composition[] | undefined, Composition[]>({
    source: () => (this.found.hasValue() ? this.found.value() : undefined),
    computation: (found, previous) => found ?? previous?.value ?? [],
  });
  protected readonly chosen = linkedSignal<Composition[], Composition | undefined>({
    source: this.results,
    computation: (results, previous) =>
      results.find((composition) => composition.code === previous?.value?.code),
  });
  protected readonly measures = computed(() =>
    this.options().filter((option) => option.unit === this.chosen()?.unit),
  );
  protected readonly measure = linkedSignal(() => this.measures()[0]?.name);

  protected submit(event: Event): void {
    event.preventDefault();
    const [composition, measure] = [this.chosen(), this.measure()];
    if (!composition || !measure || this.fields().invalid()) return;
    this.confirmed.emit({
      model: this.line().model.id,
      line: this.line().id,
      composition: composition.code,
      measure,
      factor: this.model().factor,
    });
  }
}
