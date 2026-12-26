export type FileProblem = 'not-ifc' | 'too-large';

/** Recusa na hora o que o servidor recusaria depois de um envio inteiro. */
export async function checkIfc(file: Blob, maxBytes = Infinity): Promise<FileProblem | null> {
  if (file.size > maxBytes) return 'too-large';
  const start = await file.slice(0, 200).text();
  return /^\uFEFF?\s*ISO-10303-21\s*;/.test(start) ? null : 'not-ifc';
}

/** IFC é texto e encolhe cerca de cinco vezes. */
export function gzip(file: Blob): Promise<Blob> {
  return new Response(file.stream().pipeThrough(new CompressionStream('gzip'))).blob();
}
