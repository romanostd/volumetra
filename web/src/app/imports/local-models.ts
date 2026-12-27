import { Injectable } from '@angular/core';
import { convertIfc } from '../model-viewer/convert-ifc';

const CACHE = 'volumetra-models';
const FOLDER = '/local-models/';

@Injectable({ providedIn: 'root' })
export class LocalModels {
  private lastSent?: { id: string; ifc: Blob };

  async save(id: string, ifc: Blob): Promise<void> {
    this.lastSent = { id, ifc };
    if (await this.match(fragmentsKey(id))) return;
    await this.put(ifcKey(id), ifc);
    await askToKeepStorage();
  }

  async open(id: string, signal: AbortSignal): Promise<Blob | null> {
    const converted = await this.match(fragmentsKey(id));
    if (converted) return converted;

    const saved = await this.match(ifcKey(id));
    const ifc = saved ?? (this.lastSent?.id === id ? this.lastSent.ifc : undefined);
    if (!ifc) return null;

    const fragments = await convertIfc(new Uint8Array(await ifc.arrayBuffer()), signal);
    const model = new Blob([fragments as BlobPart]);
    if (saved && (await this.put(fragmentsKey(id), model))) await this.delete(ifcKey(id));
    return model;
  }

  async savePreview(projectId: string, image: Blob): Promise<void> {
    await this.put(previewKey(projectId), image);
  }

  async preview(projectId: string): Promise<Blob | null> {
    return (await this.match(previewKey(projectId))) ?? null;
  }

  async savedKeys(): Promise<readonly string[]> {
    try {
      const requests = await (await caches.open(CACHE)).keys();
      return requests.map(({ url }) => new URL(url).pathname);
    } catch {
      return [];
    }
  }

  async deleteUnused(savedKeys: readonly string[], idsInUse: readonly string[]): Promise<void> {
    const inUse = new Set(idsInUse);
    await Promise.all(
      savedKeys.filter((key) => !inUse.has(idOf(key))).map((key) => this.delete(key)),
    );
  }

  private async put(key: string, content: Blob): Promise<boolean> {
    try {
      await (await caches.open(CACHE)).put(key, new Response(content));
      return true;
    } catch {
      return false;
    }
  }

  private async match(key: string): Promise<Blob | undefined> {
    try {
      return await (await (await caches.open(CACHE)).match(key))?.blob();
    } catch {
      return undefined;
    }
  }

  private async delete(key: string): Promise<void> {
    try {
      await (await caches.open(CACHE)).delete(key);
    } catch {
      return;
    }
  }
}

async function askToKeepStorage(): Promise<void> {
  try {
    await navigator.storage.persist();
  } catch {
    return;
  }
}

function idOf(key: string): string {
  return key.slice(FOLDER.length, key.lastIndexOf('.'));
}

function ifcKey(id: string): string {
  return `${FOLDER}${id}.ifc`;
}

function fragmentsKey(id: string): string {
  return `${FOLDER}${id}.frag`;
}

function previewKey(id: string): string {
  return `${FOLDER}${id}.webp`;
}
