import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { I18n } from '../i18n/i18n';
import { IfcUploader } from './ifc-uploader';
import { ImportsApi } from './imports-api';
import { LocalModels } from './local-models';

const SAMPLE_URL = 'sample.ifc';
const SAMPLE_NAME = 'casa-exemplo.ifc';

@Component({
  selector: 'app-upload',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [IfcUploader],
  templateUrl: './upload.html',
  styleUrl: './upload.css',
})
export class Upload {
  protected readonly i18n = inject(I18n);
  protected readonly uploader = inject(IfcUploader);
  private readonly api = inject(ImportsApi);
  private readonly router = inject(Router);

  protected readonly sampleUrl = SAMPLE_URL;
  protected readonly sampleName = SAMPLE_NAME;
  protected readonly dragging = signal(false);
  protected readonly list = rxResource({ stream: () => this.api.list() });
  protected readonly imports = computed(() =>
    this.list.hasValue() ? this.list.value().imports : [],
  );
  private readonly maxFileBytes = computed(() =>
    this.list.hasValue() ? this.list.value().limits.maxFileBytes : undefined,
  );
  protected readonly problemMessage = computed(() => {
    const problem = this.uploader.problem();
    const { errors, malformed } = this.i18n.messages().upload;
    if (!problem) return null;
    if (problem.line) return malformed(this.i18n.number(problem.line));
    return errors[problem.code] ?? errors['unavailable'];
  });

  constructor() {
    void inject(LocalModels).deleteExpired();
  }

  protected drop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    void this.send(event.dataTransfer?.files[0]);
  }

  protected async sendSample(): Promise<void> {
    await this.open(await this.uploader.uploadSample(SAMPLE_URL, SAMPLE_NAME, this.maxFileBytes()));
  }

  protected async send(file: File | undefined): Promise<void> {
    if (file) await this.open(await this.uploader.upload(file, this.maxFileBytes()));
  }

  private async open(importId: string | null): Promise<void> {
    if (importId) await this.router.navigate(['/models', importId]);
  }
}
