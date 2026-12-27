export type FileProblem = 'not-ifc' | 'too-large';

export async function checkIfc(file: Blob, maxBytes = Infinity): Promise<FileProblem | null> {
  if (file.size > maxBytes) return 'too-large';
  const start = await file.slice(0, 200).text();
  return /^\uFEFF?\s*ISO-10303-21\s*;/.test(start) ? null : 'not-ifc';
}

export function gzip(file: Blob): Promise<Blob> {
  return new Response(file.stream().pipeThrough(new CompressionStream('gzip'))).blob();
}
