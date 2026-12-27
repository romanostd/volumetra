import type { ElementRef } from '../selection/element-ref';

export interface ViewerModel {
  readonly id: string;
  readonly url: string;
}

export interface ViewerFile {
  readonly id: string;
  readonly fragments: Uint8Array;
}

export interface ElementPick {
  readonly element: ElementRef | null;
  readonly adding: boolean;
}

export type Point = readonly [x: number, y: number, z: number];

export interface PlacedElement extends ElementRef {
  readonly min: Point;
  readonly max: Point;
}

export interface ModelPlacement {
  readonly elements: readonly PlacedElement[];
  readonly farFromFirst: readonly string[];
}
