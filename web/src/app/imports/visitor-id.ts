import { readPreference, savePreference } from '../browser/preferences';

const STORAGE_KEY = 'volumetra.visitor';

export function isKnownVisitor(): boolean {
  return readPreference(STORAGE_KEY) !== null;
}

export function visitorId(): string {
  const saved = readPreference(STORAGE_KEY);
  if (saved) return saved;
  const anonymousId = crypto.randomUUID();
  savePreference(STORAGE_KEY, anonymousId);
  return anonymousId;
}
