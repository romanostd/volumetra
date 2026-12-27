import { ElementRef } from './element-ref';
import { ElementSelection } from './element-selection';

const wall: ElementRef = { modelId: 'architecture', globalId: 'wall' };
const slab: ElementRef = { modelId: 'architecture', globalId: 'slab' };
const sameIdElsewhere: ElementRef = { modelId: 'structure', globalId: 'wall' };

describe('ElementSelection', () => {
  it('keeps each element once', () => {
    const selection = new ElementSelection();

    selection.replace([wall, slab, { ...wall }]);

    expect(selection.items()).toEqual([wall, slab]);
  });

  it('tells apart equal ids from different models', () => {
    const selection = new ElementSelection();

    selection.replace([wall]);
    selection.toggle(sameIdElsewhere);

    expect(selection.items()).toEqual([wall, sameIdElsewhere]);
  });

  it('adds and removes with toggle, and shows the latest one', () => {
    const selection = new ElementSelection();

    selection.toggle(wall);
    selection.toggle(slab);
    expect(selection.last()).toEqual(slab);

    selection.toggle(slab);
    expect(selection.items()).toEqual([wall]);
    expect(selection.has(slab)).toBe(false);
    expect(selection.last()).toEqual(wall);
  });

  it('has no latest element after clearing', () => {
    const selection = new ElementSelection();
    selection.replace([wall]);

    selection.clear();

    expect(selection.last()).toBeNull();
  });
});
