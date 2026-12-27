import { readPreference, savePreference } from './preferences';

describe('preferences', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
  });

  it('remembers a value', () => {
    savePreference('key', 'value');

    expect(readPreference('key')).toBe('value');
  });

  it('keeps the site working when the browser blocks storage', () => {
    const blocked = () => {
      throw new DOMException('blocked', 'SecurityError');
    };
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(blocked);
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(blocked);

    expect(() => savePreference('key', 'value')).not.toThrow();
    expect(readPreference('key')).toBeNull();
  });
});
