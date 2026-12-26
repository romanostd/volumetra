type Reply = { fragments: Uint8Array } | { error: string };

/**
 * O web-ifc não devolve a memória nativa depois de converter. Num worker descartável
 * ela some junto com o worker, e a conversão não trava a tela.
 */
export async function convertIfc(ifc: Uint8Array, signal: AbortSignal): Promise<Uint8Array> {
  signal.throwIfAborted();
  const worker = new Worker(new URL('./ifc-conversion.worker', import.meta.url), {
    type: 'module',
  });
  try {
    return await new Promise<Uint8Array>((resolve, reject) => {
      signal.addEventListener('abort', () => reject(signal.reason), { once: true });
      worker.onerror = (event) => reject(new Error(event.message));
      worker.onmessage = ({ data }: MessageEvent<Reply>) =>
        'error' in data ? reject(new Error(data.error)) : resolve(data.fragments);
      worker.postMessage({ ifc, wasm: new URL('engine/', document.baseURI).href }, [ifc.buffer]);
    });
  } finally {
    worker.terminate();
  }
}
