import type { ElementRef } from '../selection/element-ref';

export interface Appearance {
  selected: readonly ElementRef[];
  isolate: boolean;
  marked: readonly ElementRef[];
  hidden: readonly ElementRef[];
}
