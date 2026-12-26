import summary from '../examples/summary.json';
import { MESSAGES } from './messages';

describe('messages', () => {
  it('translates the same types and quantities in every language', () => {
    const { 'pt-BR': pt, en } = MESSAGES;

    expect(Object.keys(en.types).sort()).toEqual(Object.keys(pt.types).sort());
    expect(Object.keys(en.quantities).sort()).toEqual(Object.keys(pt.quantities).sort());
  });

  it('names every example', () => {
    for (const messages of Object.values(MESSAGES)) {
      expect(Object.keys(messages.examples).sort()).toEqual(Object.keys(summary).sort());
    }
  });
});
