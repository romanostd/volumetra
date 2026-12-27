const MAX_LENGTH = 100;

export function projectNameOf(fileNames: readonly string[]): string {
  const name = fileNames.map((fileName) => fileName.replace(/\.ifc$/i, '')).join(' + ');
  return name.length > MAX_LENGTH ? `${name.slice(0, MAX_LENGTH - 1)}…` : name;
}
