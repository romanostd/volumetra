import { Injectable } from '@angular/core';
import { convertIfc } from '../model-viewer/convert-ifc';

const CACHE = 'volumetra-models';
const EXPIRES = 'X-Expires';

/**
 * O 3D de um arquivo enviado fica só neste navegador; o servidor guarda apenas as quantidades.
 * O IFC é salvo antes de converter, para que recarregar a página no meio não perca nada.
 */
@Injectable({ providedIn: 'root' })
export class LocalModels {
  /** Reserva para quando o navegador recusa guardar, como em algumas janelas anônimas. */
  private latest?: { id: string; ifc: Blob };

  async save(id: string, ifc: Blob, expiresAt: string): Promise<void> {
    this.latest = { id, ifc };
    try {
      await this.put(ifcKey(id), ifc, expiresAt);
    } catch {
      return;
    }
  }

  /** @returns null quando o arquivo não está neste navegador. */
  async open(id: string, signal: AbortSignal): Promise<Blob | null> {
    const converted = await this.match(fragmentsKey(id));
    if (converted) return converted.blob();

    const saved = await this.match(ifcKey(id));
    const ifc = (await saved?.blob()) ?? (this.latest?.id === id ? this.latest.ifc : undefined);
    if (!ifc) return null;

    const fragments = await convertIfc(new Uint8Array(await ifc.arrayBuffer()), signal);
    const model = new Blob([fragments as BlobPart]);
    if (saved) {
      try {
        await this.put(fragmentsKey(id), model, saved.headers.get(EXPIRES) ?? '');
        await (await caches.open(CACHE)).delete(ifcKey(id));
      } catch {
        return model;
      }
    }
    return model;
  }

  /** Apaga o que já venceu no servidor. */
  async prune(now = Date.now()): Promise<void> {
    try {
      const cache = await caches.open(CACHE);
      for (const request of await cache.keys()) {
        const expires = (await cache.match(request))?.headers.get(EXPIRES);
        if (!expires || Date.parse(expires) <= now) await cache.delete(request);
      }
    } catch {
      return;
    }
  }

  private async put(key: string, content: Blob, expiresAt: string): Promise<void> {
    const cache = await caches.open(CACHE);
    await cache.put(key, new Response(content, { headers: { [EXPIRES]: expiresAt } }));
  }

  private async match(key: string): Promise<Response | undefined> {
    try {
      return await (await caches.open(CACHE)).match(key);
    } catch {
      return undefined;
    }
  }
}

function ifcKey(id: string): string {
  return `/local-models/${id}.ifc`;
}

function fragmentsKey(id: string): string {
  return `/local-models/${id}.frag`;
}
