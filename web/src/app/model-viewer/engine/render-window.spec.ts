import { RenderWindow } from './render-window';

describe('RenderWindow', () => {
  it('draws for a moment after a change and then rests', () => {
    const drawing = new RenderWindow();

    drawing.extend(1000);

    expect([999, 1400, 1501].map((now) => drawing.isOpen(now))).toEqual([true, true, false]);
  });

  it('keeps drawing until every pending change has finished', () => {
    const drawing = new RenderWindow();
    const finishFirst = drawing.hold();
    const finishSecond = drawing.hold();

    finishFirst();
    finishFirst();
    expect(drawing.isOpen(0)).toBe(true);

    finishSecond();
    expect(drawing.isOpen(0)).toBe(false);
  });
});
