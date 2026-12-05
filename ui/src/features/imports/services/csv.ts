export { csvCell } from '@/shared/lib/spreadsheet';

export interface ParsedCsv {
  headers: string[];
  rows: Record<string, string>[];
}

function normalizeHeader(value: string): string {
  return value
    .trim()
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '_')
    .replace(/^_|_$/g, '');
}

export function parseCsv(input: string): ParsedCsv {
  const matrix: string[][] = [];
  let row: string[] = [];
  let field = '';
  let quoted = false;

  for (let index = 0; index < input.length; index += 1) {
    const character = input[index];
    if (quoted) {
      if (character === '"' && input[index + 1] === '"') {
        field += '"';
        index += 1;
      } else if (character === '"') quoted = false;
      else field += character;
    } else if (character === '"') quoted = true;
    else if (character === ',') {
      row.push(field);
      field = '';
    } else if (character === '\n' || character === '\r') {
      if (character === '\r' && input[index + 1] === '\n') index += 1;
      row.push(field);
      if (row.some((value) => value.trim() !== '')) matrix.push(row);
      row = [];
      field = '';
    } else field += character;
  }
  if (quoted) throw new Error('The CSV contains an unclosed quoted value.');
  row.push(field);
  if (row.some((value) => value.trim() !== '')) matrix.push(row);
  if (matrix.length < 2)
    throw new Error('The CSV must include a header and at least one data row.');

  const headers = (matrix[0] ?? []).map(normalizeHeader);
  if (headers.some((header) => !header)) throw new Error('Every CSV column needs a header.');
  if (new Set(headers).size !== headers.length) throw new Error('CSV headers must be unique.');
  const rows = matrix
    .slice(1)
    .map((values) =>
      Object.fromEntries(headers.map((header, index) => [header, values[index]?.trim() ?? ''])),
    );
  return { headers, rows };
}

export function downloadCsv(fileName: string, content: string): void {
  const blob = new Blob([content], { type: 'text/csv;charset=utf-8' });
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}
