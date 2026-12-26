import { IfcImporter } from '@thatopen/fragments';
import { readFile, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';

const [source, target] = process.argv.slice(2);
const importer = new IfcImporter();
importer.wasm = {
  absolute: true,
  path: fileURLToPath(new URL('../node_modules/web-ifc/', import.meta.url)),
};
await writeFile(target, await importer.process({ bytes: await readFile(source) }));
