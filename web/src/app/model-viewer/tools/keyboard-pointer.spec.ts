import { keyboardAction } from './keyboard-pointer';

function press(key: string, modifiers: { shiftKey?: boolean; ctrlKey?: boolean } = {}) {
  const event = { key, shiftKey: false, ctrlKey: false, metaKey: false, ...modifiers };
  return keyboardAction(event, { x: 5, y: 50 }, 100, 100);
}

describe('keyboardAction', () => {
  it('moves the pointer without leaving the view', () => {
    expect(press('ArrowLeft')).toEqual({ kind: 'move', to: { x: 0, y: 50 } });
    expect(press('ArrowDown')).toEqual({ kind: 'move', to: { x: 5, y: 62 } });
  });

  it('turns the camera with shift', () => {
    expect(press('ArrowRight', { shiftKey: true })).toMatchObject({ kind: 'orbit', polar: 0 });
  });

  it('adds to the selection with a modifier', () => {
    expect(press('Enter')).toEqual({ kind: 'press', adding: false });
    expect(press('Enter', { ctrlKey: true })).toEqual({ kind: 'press', adding: true });
  });

  it('leaves other keys to the browser', () => {
    expect(press('Tab')).toBeNull();
    expect(press('+', { ctrlKey: true })).toBeNull();
  });
});
