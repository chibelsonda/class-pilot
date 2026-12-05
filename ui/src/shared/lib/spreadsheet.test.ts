import { describe, expect, it } from 'vitest';
import { csvCell, spreadsheetCellText } from './spreadsheet';

describe('spreadsheet export safety', () => {
  it('neutralizes formula-like user strings without changing negative numbers', () => {
    expect(spreadsheetCellText('=HYPERLINK("https://example.test")')).toBe(
      '\'=HYPERLINK("https://example.test")',
    );
    expect(spreadsheetCellText(-5)).toBe('-5');
  });

  it('quotes CSV delimiters and embedded quotes', () => {
    expect(csvCell('Math, "Advanced"')).toBe('"Math, ""Advanced"""');
  });
});
