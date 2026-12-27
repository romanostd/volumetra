const EVENT_END = '\n\n';
const DATA_FIELD = 'data:';

export function lastCompleteEvent(stream: string): string | null {
  const end = stream.lastIndexOf(EVENT_END);
  if (end < 0) return null;
  const event = stream.slice(stream.lastIndexOf(EVENT_END, end - 1) + 1, end);
  const data = event
    .split('\n')
    .filter((line) => line.startsWith(DATA_FIELD))
    .map((line) => line.slice(DATA_FIELD.length).trimStart());
  return data.length ? data.join('\n') : null;
}
