import { LocalModels } from './local-models';

class StoredBlob {
  constructor(private readonly content: Blob) {}

  blob(): Promise<Blob> {
    return Promise.resolve(this.content);
  }
}

describe('LocalModels', () => {
  const stored = new Map<string, StoredBlob>();

  beforeEach(() => {
    stored.clear();
    vi.stubGlobal('Response', StoredBlob);
    vi.stubGlobal('caches', {
      open: () =>
        Promise.resolve({
          put: (key: string, response: StoredBlob) => Promise.resolve(stored.set(key, response)),
          match: (key: string) => Promise.resolve(stored.get(key)),
          delete: (key: string) => Promise.resolve(stored.delete(key)),
          keys: () =>
            Promise.resolve([...stored.keys()].map((key) => ({ url: `https://site${key}` }))),
        }),
    });
  });

  afterEach(() => vi.unstubAllGlobals());

  it('deletes what no project uses, but not what arrived after the projects were asked for', async () => {
    const models = new LocalModels();
    await models.save('used', new Blob(['a']));
    await models.save('forgotten', new Blob(['b']));
    await models.savePreview('project', new Blob(['c']));
    const keys = await models.savedKeys();
    await models.save('arriving', new Blob(['d']));

    await models.deleteUnused(keys, ['project', 'used']);

    expect([...stored.keys()]).toEqual([
      '/local-models/used.ifc',
      '/local-models/project.webp',
      '/local-models/arriving.ifc',
    ]);
  });
});
