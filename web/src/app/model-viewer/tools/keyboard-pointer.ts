import type { ScreenPoint } from '../projection';

const STEP_PX = 12;
const TURN = Math.PI / 24;
const ZOOM = 0.15;

export type KeyboardAction =
  | { readonly kind: 'move'; readonly to: ScreenPoint }
  | { readonly kind: 'orbit'; readonly azimuth: number; readonly polar: number }
  | { readonly kind: 'zoom'; readonly amount: number }
  | { readonly kind: 'press'; readonly adding: boolean }
  | { readonly kind: 'cancel' };

export interface KeyPress {
  readonly key: string;
  readonly shiftKey: boolean;
  readonly ctrlKey: boolean;
  readonly metaKey: boolean;
}

const ARROWS: Readonly<Record<string, readonly [x: number, y: number]>> = {
  ArrowLeft: [-1, 0],
  ArrowRight: [1, 0],
  ArrowUp: [0, -1],
  ArrowDown: [0, 1],
};

export function keyboardAction(
  { key, shiftKey, ctrlKey, metaKey }: KeyPress,
  from: ScreenPoint,
  width: number,
  height: number,
): KeyboardAction | null {
  const arrow = ctrlKey || metaKey ? undefined : ARROWS[key];
  if (arrow && shiftKey) {
    return { kind: 'orbit', azimuth: arrow[0] * TURN, polar: arrow[1] * TURN };
  }
  if (arrow) {
    return {
      kind: 'move',
      to: {
        x: clamp(from.x + arrow[0] * STEP_PX, width),
        y: clamp(from.y + arrow[1] * STEP_PX, height),
      },
    };
  }
  if (key !== 'Enter' && (ctrlKey || metaKey)) return null;
  if (key === '+' || key === '=') return { kind: 'zoom', amount: ZOOM };
  if (key === '-') return { kind: 'zoom', amount: -ZOOM };
  if (key === 'Enter' || key === ' ') {
    return { kind: 'press', adding: shiftKey || ctrlKey || metaKey };
  }
  if (key === 'Escape') return { kind: 'cancel' };
  return null;
}

function clamp(value: number, max: number): number {
  return Math.min(Math.max(value, 0), max);
}
