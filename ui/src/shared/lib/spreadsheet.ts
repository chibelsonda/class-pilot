export function spreadsheetCellText(value: unknown): string {
  let text = '';
  let userControlledString = false;
  if (typeof value === 'string') {
    text = value;
    userControlledString = true;
  } else if (typeof value === 'number' || typeof value === 'boolean' || typeof value === 'bigint') {
    text = String(value);
  } else if (value !== null && typeof value === 'object') {
    text = JSON.stringify(value) ?? '';
    userControlledString = true;
  }
  return userControlledString && /^[=+\-@\t\r]/.test(text) ? `'${text}` : text;
}

export function csvCell(value: unknown): string {
  const text = spreadsheetCellText(value);
  return /[",\n\r]/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
}
