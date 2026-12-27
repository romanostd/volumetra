import { DestroyRef, Injectable, inject } from '@angular/core';
import { LocalModels } from '../imports/local-models';
import { ProjectView } from '../projects/projects-api';

export type Previews = ReadonlyMap<string, string>;

@Injectable()
export class ProjectPreviews {
  private readonly localModels = inject(LocalModels);
  private readonly urls: string[] = [];

  constructor() {
    inject(DestroyRef).onDestroy(() => this.urls.forEach((url) => URL.revokeObjectURL(url)));
  }

  async load(projects: readonly ProjectView[]): Promise<Previews> {
    const previews = new Map<string, string>();
    for (const { id, models } of projects) {
      const image = models.length ? await this.localModels.preview(id) : null;
      if (!image) continue;
      const url = URL.createObjectURL(image);
      this.urls.push(url);
      previews.set(id, url);
    }
    return previews;
  }
}
