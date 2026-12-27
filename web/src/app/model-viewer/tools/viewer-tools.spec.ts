import { ViewerTools } from './viewer-tools';

describe('ViewerTools', () => {
  it('finishes a measurement with the second point and starts another', () => {
    const tools = new ViewerTools();
    tools.toggleMeasuring();

    tools.addPoint([0, 0, 0]);
    expect(tools.pendingPoint()).toEqual([0, 0, 0]);
    tools.addPoint([0, 3, 0]);

    expect(tools.measurements()).toEqual([{ start: [0, 0, 0], end: [0, 3, 0] }]);
    expect(tools.pendingPoint()).toBeNull();
    expect(tools.measuring()).toBe(true);
  });

  it('cancels the open point first and the ruler after', () => {
    const tools = new ViewerTools();
    tools.toggleMeasuring();
    tools.addPoint([0, 0, 0]);

    tools.cancel();
    expect(tools.pendingPoint()).toBeNull();
    expect(tools.measuring()).toBe(true);

    tools.cancel();
    expect(tools.measuring()).toBe(false);
  });

  it('keeps the fade the person chose when a suggestion ends', () => {
    const tools = new ViewerTools();
    tools.toggleFade();

    tools.suggestFade(true);
    tools.suggestFade(false);

    expect(tools.fading()).toBe(true);
  });

  it('turns off a suggested fade with one press', () => {
    const tools = new ViewerTools();
    tools.suggestFade(true);

    tools.toggleFade();

    expect(tools.fading()).toBe(false);
  });

  it('changes a section only while there is one', () => {
    const tools = new ViewerTools();
    tools.changeSection({ position: 0.2 });
    expect(tools.section()).toBeNull();

    tools.toggleSection();
    tools.changeSection({ position: 0.2 });
    expect(tools.section()).toEqual({ axis: 'y', position: 0.2, flipped: false });
  });

  it('goes back to the start on reset', () => {
    const tools = new ViewerTools();
    tools.toggleSection();
    tools.toggleMeasuring();
    tools.addPoint([0, 0, 0]);
    tools.toggleFade();

    tools.reset();

    expect(tools.section()).toBeNull();
    expect(tools.measuring()).toBe(false);
    expect(tools.pendingPoint()).toBeNull();
    expect(tools.fading()).toBe(false);
  });
});
