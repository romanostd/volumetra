/// <reference lib="webworker" />
import { IfcImporter } from '@thatopen/fragments';

addEventListener('message', async ({ data }: MessageEvent<{ ifc: Uint8Array; wasm: string }>) => {
  try {
    const importer = new IfcImporter();
    importer.wasm = { absolute: true, path: data.wasm };
    const fragments = await importer.process({ bytes: data.ifc });
    postMessage({ fragments }, [fragments.buffer]);
  } catch (error) {
    postMessage({ error: String(error) });
  }
});
