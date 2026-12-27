import { crc32 } from 'node:zlib';

const MAIN = 'http://schemas.openxmlformats.org/spreadsheetml/2006/main';
const LINKS = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships';
const PACKAGE = 'http://schemas.openxmlformats.org/package/2006/relationships';

type Row = readonly (string | number | null)[];

export type Sheets = Readonly<Record<string, Readonly<Record<number, Row>>>>;

export function workbook(sheets: Sheets): Buffer {
  const names = Object.keys(sheets);
  const texts: string[] = [];
  const parts = names.map((name, index) => [
    `xl/worksheets/sheet${index + 1}.xml`,
    sheetXml(sheets[name], texts),
  ]);
  const list = names.map(
    (name, index) => `<sheet name="${name}" sheetId="${index + 1}" r:id="r${index + 1}"/>`,
  );
  const targets = names.map(
    (_, index) => `<Relationship Id="r${index + 1}" Target="worksheets/sheet${index + 1}.xml"/>`,
  );
  return zip({
    ...Object.fromEntries(parts),
    'xl/workbook.xml': `<workbook xmlns="${MAIN}" xmlns:r="${LINKS}"><sheets>${list.join('')}</sheets></workbook>`,
    'xl/_rels/workbook.xml.rels': `<Relationships xmlns="${PACKAGE}">${targets.join('')}</Relationships>`,
    'xl/sharedStrings.xml': `<sst xmlns="${MAIN}">${texts.map((text) => `<si><t>${text}</t></si>`).join('')}</sst>`,
  });
}

function sheetXml(rows: Readonly<Record<number, Row>>, texts: string[]): string {
  const xml = Object.entries(rows).map(([number, cells]) => {
    const filled = cells.map((cell, index) =>
      cellXml(cell, `${columnName(index)}${number}`, texts),
    );
    return `<row r="${number}">${filled.join('')}</row>`;
  });
  return `<worksheet xmlns="${MAIN}"><sheetData>${xml.join('')}</sheetData></worksheet>`;
}

function cellXml(cell: string | number | null, address: string, texts: string[]): string {
  if (cell === null) return '';
  if (typeof cell === 'number') return `<c r="${address}"><v>${cell}</v></c>`;
  return `<c r="${address}" t="s"><v>${texts.push(cell) - 1}</v></c>`;
}

function columnName(index: number): string {
  return String.fromCharCode('A'.charCodeAt(0) + index);
}

function zip(files: Readonly<Record<string, string>>): Buffer {
  const contents: Buffer[] = [];
  const directory: Buffer[] = [];
  let offset = 0;
  for (const [name, text] of Object.entries(files)) {
    const path = Buffer.from(name);
    const data = Buffer.from(text);
    const sizes = Buffer.alloc(16);
    sizes.writeUInt32LE(crc32(data), 0);
    sizes.writeUInt32LE(data.length, 4);
    sizes.writeUInt32LE(data.length, 8);
    sizes.writeUInt16LE(path.length, 12);
    const stored = Buffer.from([20, 0, 0, 8, 0, 0, 0, 0, 0, 0]);
    const start = Buffer.alloc(4);
    start.writeUInt32LE(offset);
    contents.push(Buffer.from('PK\x03\x04'), stored, sizes, path, data);
    directory.push(
      Buffer.from('PK\x01\x02\x14\x00', 'latin1'),
      stored,
      sizes,
      Buffer.alloc(10),
      start,
      path,
    );
    offset += 30 + path.length + data.length;
  }
  const index = Buffer.concat(directory);
  const end = Buffer.alloc(18);
  end.writeUInt16LE(directory.length / 6, 4);
  end.writeUInt16LE(directory.length / 6, 6);
  end.writeUInt32LE(index.length, 8);
  end.writeUInt32LE(offset, 12);
  return Buffer.concat([...contents, index, Buffer.from('PK\x05\x06'), end]);
}
