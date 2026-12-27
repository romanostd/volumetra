import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { I18n } from '../i18n/i18n';
import { IfcUploader, SampleFile } from '../imports/ifc-uploader';
import { ImportView, ImportsApi } from '../imports/imports-api';

const SAMPLE: SampleFile = { url: 'sample.ifc', name: 'casa-exemplo.ifc' };
const SAMPLE_SET: readonly SampleFile[] = [
  SAMPLE,
  { url: 'sample-structural.ifc', name: 'casa-exemplo-estrutura.ifc' },
  { url: 'sample-hvac.ifc', name: 'casa-exemplo-climatizacao.ifc' },
];

@Component({
  selector: 'app-model-import',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [IfcUploader],
  templateUrl: './model-import.html',
  styleUrl: './model-import.css',
  host: { '[class.compact]': 'compact()' },
})
export class ModelImport {
  readonly disabled = input(false);
  readonly compact = input(false);
  readonly imported = output<readonly ImportView[]>();

  protected readonly i18n = inject(I18n);
  protected readonly uploader = inject(IfcUploader);
  private readonly api = inject(ImportsApi);

  protected readonly sample = SAMPLE;
  protected readonly dragging = signal(false);
  protected readonly quota = rxResource({ stream: () => this.api.list() });
  private readonly maxFileBytes = computed(() =>
    this.quota.hasValue() ? this.quota.value().limits.maxFileBytes : undefined,
  );
  protected readonly problemMessage = computed(() => {
    const problem = this.uploader.problem();
    if (!problem) return null;
    const { errors, malformed, notSent } = this.i18n.messages().upload;
    const reason = problem.line
      ? malformed(this.i18n.number(problem.line))
      : (errors[problem.code] ?? errors['unavailable']);
    return problem.fileName ? notSent(problem.fileName, reason) : reason;
  });

  protected drop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    void this.send(event.dataTransfer?.files);
  }

  protected async sendSample(): Promise<void> {
    this.finish(await this.uploader.uploadSamples([SAMPLE], this.maxFileBytes()));
  }

  protected async sendSampleSet(): Promise<void> {
    this.finish(await this.uploader.uploadSamples(SAMPLE_SET, this.maxFileBytes()));
  }

  protected async send(files: FileList | null | undefined): Promise<void> {
    if (!files?.length || this.disabled()) return;
    this.finish(await this.uploader.uploadAll([...files], this.maxFileBytes()));
  }

  private finish(accepted: readonly ImportView[]): void {
    if (accepted.length) this.imported.emit(accepted);
    this.quota.reload();
  }
}
