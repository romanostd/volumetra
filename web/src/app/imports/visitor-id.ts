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

export async function browserCode(): Promise<string> {
  const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(visitorId()));
  return Array.from(new Uint8Array(digest), (byte) => byte.toString(16).padStart(2, '0')).join('');
}
