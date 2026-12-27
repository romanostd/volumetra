export interface ElementRef {
  readonly modelId: string;
  readonly globalId: string;
}

export function elementKey({ modelId, globalId }: ElementRef): string {
  return `${modelId}/${globalId}`;
}
