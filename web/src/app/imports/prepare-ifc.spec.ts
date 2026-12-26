import { checkIfc } from './prepare-ifc';

describe('checkIfc', () => {
  it('accepts an IFC, with or without a byte order mark', async () => {
    expect(await checkIfc(new Blob(['ISO-10303-21;\nHEADER;']))).toBeNull();
    expect(await checkIfc(new Blob(['\uFEFFISO-10303-21;']))).toBeNull();
  });

  it('refuses other files and files over the limit before sending them', async () => {
    expect(await checkIfc(new Blob(['PK\u0003\u0004']))).toBe('not-ifc');
    expect(await checkIfc(new Blob(['ISO-10303-21;']), 5)).toBe('too-large');
  });
});
