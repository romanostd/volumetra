import { lastCompleteEvent } from './event-stream';

describe('lastCompleteEvent', () => {
  it('ignores an event that is still arriving', () => {
    expect(lastCompleteEvent('')).toBeNull();
    expect(lastCompleteEvent('data: {"a"')).toBeNull();
    expect(lastCompleteEvent('data: 1\n\nid: 2\ndata: 2\n\ndata: 3')).toBe('2');
  });
});
