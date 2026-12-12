import type { ScheduleEntryApiRow } from '@/shared/types/database';
import { formatMinuteOfDay } from '@/shared/utils/time';
import { csvCell } from '@/shared/lib/spreadsheet';

export type TimetableReportEntry = Pick<
  ScheduleEntryApiRow,
  | 'entry_uuid'
  | 'assignment_uuid'
  | 'meeting_index'
  | 'subject_name'
  | 'target_uuid'
  | 'target_name'
  | 'teacher_name'
  | 'room_uuid'
  | 'room_name'
  | 'day_of_week'
  | 'starts_at_minute'
  | 'ends_at_minute'
  | 'is_locked'
>;
export type ScheduleChangeStatus = 'added' | 'removed' | 'changed' | 'unchanged';

export interface ScheduleComparisonRow {
  key: string;
  status: ScheduleChangeStatus;
  before: TimetableReportEntry | null;
  after: TimetableReportEntry | null;
}

export interface ScheduleComparison {
  rows: ScheduleComparisonRow[];
  added: number;
  removed: number;
  changed: number;
  unchanged: number;
}

export interface ScheduleReportContext {
  schoolName: string;
  schoolCode?: string | null | undefined;
  schoolYearName?: string | null | undefined;
  termName: string;
  versionLabel: string;
  versionStatus?: string | undefined;
  revision?: number | undefined;
  viewLabel?: string;
  resourceName?: string;
  resourceDetail?: string | undefined;
  generatedAt?: string;
}

const dayNames: Record<number, string> = {
  1: 'Monday',
  2: 'Tuesday',
  3: 'Wednesday',
  4: 'Thursday',
  5: 'Friday',
  6: 'Saturday',
};

const excelGridStartMinute = 7 * 60;
const excelGridEndMinute = 17 * 60;
const excelGridIntervalMinutes = 60;

interface TimetableSlot {
  startsAtMinute: number;
  endsAtMinute: number;
}

function buildExcelTimetableSlots(entries: TimetableReportEntry[]): TimetableSlot[] {
  const slots = new Map<string, TimetableSlot>();

  for (
    let startsAtMinute = excelGridStartMinute;
    startsAtMinute < excelGridEndMinute;
    startsAtMinute += excelGridIntervalMinutes
  ) {
    const endsAtMinute = startsAtMinute + excelGridIntervalMinutes;
    slots.set(`${startsAtMinute}:${endsAtMinute}`, { startsAtMinute, endsAtMinute });
  }

  for (const entry of entries) {
    slots.set(`${entry.starts_at_minute}:${entry.ends_at_minute}`, {
      startsAtMinute: entry.starts_at_minute,
      endsAtMinute: entry.ends_at_minute,
    });
  }

  return [...slots.values()].sort(
    (left, right) =>
      left.startsAtMinute - right.startsAtMinute || left.endsAtMinute - right.endsAtMinute,
  );
}

function entryKey(entry: TimetableReportEntry): string {
  return `${entry.assignment_uuid}:${entry.meeting_index}`;
}

function sortEntries(entries: TimetableReportEntry[]): TimetableReportEntry[] {
  return [...entries].sort(
    (left, right) =>
      left.day_of_week - right.day_of_week ||
      left.starts_at_minute - right.starts_at_minute ||
      left.target_name.localeCompare(right.target_name) ||
      left.subject_name.localeCompare(right.subject_name),
  );
}

function hasPlacementChanged(before: TimetableReportEntry, after: TimetableReportEntry): boolean {
  return (
    before.day_of_week !== after.day_of_week ||
    before.starts_at_minute !== after.starts_at_minute ||
    before.ends_at_minute !== after.ends_at_minute ||
    before.room_uuid !== after.room_uuid ||
    before.teacher_name !== after.teacher_name ||
    before.target_uuid !== after.target_uuid
  );
}

export function compareScheduleEntries(
  baseline: TimetableReportEntry[],
  current: TimetableReportEntry[],
): ScheduleComparison {
  const before = new Map(baseline.map((entry) => [entryKey(entry), entry]));
  const after = new Map(current.map((entry) => [entryKey(entry), entry]));
  const keys = new Set([...before.keys(), ...after.keys()]);
  const rows: ScheduleComparisonRow[] = [];

  for (const key of keys) {
    const previousEntry = before.get(key) ?? null;
    const currentEntry = after.get(key) ?? null;
    const status: ScheduleChangeStatus = !previousEntry
      ? 'added'
      : !currentEntry
        ? 'removed'
        : hasPlacementChanged(previousEntry, currentEntry)
          ? 'changed'
          : 'unchanged';
    rows.push({ key, status, before: previousEntry, after: currentEntry });
  }

  rows.sort((left, right) => {
    const leftEntry = left.after ?? left.before;
    const rightEntry = right.after ?? right.before;
    if (!leftEntry || !rightEntry) return 0;
    return (
      leftEntry.day_of_week - rightEntry.day_of_week ||
      leftEntry.starts_at_minute - rightEntry.starts_at_minute ||
      leftEntry.target_name.localeCompare(rightEntry.target_name)
    );
  });

  return {
    rows,
    added: rows.filter((row) => row.status === 'added').length,
    removed: rows.filter((row) => row.status === 'removed').length,
    changed: rows.filter((row) => row.status === 'changed').length,
    unchanged: rows.filter((row) => row.status === 'unchanged').length,
  };
}

function reportRows(entries: TimetableReportEntry[]): Array<Array<string | number | boolean>> {
  return sortEntries(entries).map((entry) => [
    dayNames[entry.day_of_week] ?? `Day ${entry.day_of_week}`,
    formatMinuteOfDay(entry.starts_at_minute),
    formatMinuteOfDay(entry.ends_at_minute),
    entry.subject_name,
    entry.target_name,
    entry.teacher_name,
    entry.room_name,
    entry.is_locked ? 'Yes' : 'No',
  ]);
}

const reportHeaders = [
  'Day',
  'Start',
  'End',
  'Subject',
  'Class or group',
  'Teacher',
  'Room',
  'Locked',
];

export function buildScheduleCsv(entries: TimetableReportEntry[]): string {
  return `${[reportHeaders, ...reportRows(entries)]
    .map((row) => row.map(csvCell).join(','))
    .join('\n')}\n`;
}

function escapeXml(value: string | number | boolean): string {
  return String(value)
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&apos;');
}

export function buildScheduleExcelXml(
  entries: TimetableReportEntry[],
  context: ScheduleReportContext,
): string {
  const sortedEntries = sortEntries(entries);
  const timetableSlots = buildExcelTimetableSlots(sortedEntries);
  const weeklyMinutes = sortedEntries.reduce(
    (total, entry) => total + entry.ends_at_minute - entry.starts_at_minute,
    0,
  );
  const subjectCount = new Set(sortedEntries.map((entry) => entry.subject_name)).size;
  const schoolLabel = context.schoolCode
    ? `${context.schoolName} · School ID ${context.schoolCode}`
    : context.schoolName;
  const versionStatus = context.versionStatus?.replaceAll('_', ' ') ?? 'Not specified';
  const revisionLabel = context.revision === undefined ? '' : ` · Revision ${context.revision}`;
  const viewLabel = context.viewLabel ?? 'Master timetable';
  const resourceName = context.resourceName ?? 'All scheduled meetings';
  const generatedAt = context.generatedAt ?? 'Generated from ClassPilot';

  const textCell = (
    value: string | number | boolean,
    styleId: string,
    options: { mergeAcross?: number; index?: number } = {},
  ): string => {
    const mergeAcross =
      options.mergeAcross === undefined ? '' : ` ss:MergeAcross="${options.mergeAcross}"`;
    const index = options.index === undefined ? '' : ` ss:Index="${options.index}"`;
    return `<Cell${index}${mergeAcross} ss:StyleID="${styleId}"><Data ss:Type="String">${escapeXml(value)}</Data></Cell>`;
  };
  const numberCell = (value: number, styleId: string): string =>
    `<Cell ss:StyleID="${styleId}"><Data ss:Type="Number">${value}</Data></Cell>`;
  const metadataRow = (
    leftLabel: string,
    leftValue: string,
    rightLabel: string,
    rightValue: string,
  ): string =>
    `<Row ss:Height="21">${textCell(leftLabel, 'MetaLabel')}${textCell(leftValue, 'MetaValue', { mergeAcross: 2 })}${textCell(rightLabel, 'MetaLabel')}${textCell(rightValue, 'MetaValue', { mergeAcross: 1 })}</Row>`;

  const weeklyRows = timetableSlots
    .map((slot, slotIndex) => {
      const meetingsByDay = [1, 2, 3, 4, 5, 6].map((day) =>
        sortedEntries.filter(
          (entry) =>
            entry.day_of_week === day &&
            entry.starts_at_minute === slot.startsAtMinute &&
            entry.ends_at_minute === slot.endsAtMinute,
        ),
      );
      const maxMeetings = Math.max(1, ...meetingsByDay.map((meetings) => meetings.length));
      const meetingCells = meetingsByDay
        .map((meetings) => {
          if (!meetings.length) return textCell('', 'EmptyMeeting');
          const value = meetings
            .map(
              (entry) =>
                `${entry.subject_name}\n${entry.target_name}\n${entry.teacher_name} · ${entry.room_name}${entry.is_locked ? '\nLocked placement' : ''}`,
            )
            .join('\n\n');
          return textCell(value, slotIndex % 2 === 0 ? 'MeetingBlue' : 'MeetingGreen');
        })
        .join('');
      return `<Row ss:Height="${Math.max(54, maxMeetings * 62)}">${textCell(
        `${formatMinuteOfDay(slot.startsAtMinute)}–${formatMinuteOfDay(slot.endsAtMinute)}`,
        'TimeCell',
      )}${meetingCells}</Row>`;
    })
    .join('');

  const detailRows = reportRows(sortedEntries)
    .map(
      (row, rowIndex) =>
        `<Row>${row
          .map((cell) => textCell(cell, rowIndex % 2 === 0 ? 'DetailCell' : 'DetailCellAlt'))
          .join('')}</Row>`,
    )
    .join('');

  return `<?xml version="1.0"?><?mso-application progid="Excel.Sheet"?>
<Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet" xmlns:o="urn:schemas-microsoft-com:office:office" xmlns:x="urn:schemas-microsoft-com:office:excel" xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet">
<DocumentProperties xmlns="urn:schemas-microsoft-com:office:office"><Title>${escapeXml(context.schoolName)} schedule</Title><Subject>${escapeXml(`${viewLabel} schedule`)}</Subject><Company>ClassPilot</Company></DocumentProperties>
<Styles>
<Style ss:ID="Default" ss:Name="Normal"><Alignment ss:Vertical="Top"/><Font ss:FontName="Calibri" ss:Size="10" ss:Color="#0F172A"/></Style>
<Style ss:ID="Title"><Alignment ss:Vertical="Center"/><Font ss:FontName="Calibri" ss:Size="20" ss:Bold="1" ss:Color="#FFFFFF"/><Interior ss:Color="#1E3A8A" ss:Pattern="Solid"/></Style>
<Style ss:ID="Subtitle"><Alignment ss:Vertical="Center"/><Font ss:FontName="Calibri" ss:Size="11" ss:Color="#DBEAFE"/><Interior ss:Color="#1E3A8A" ss:Pattern="Solid"/></Style>
<Style ss:ID="MetaLabel"><Alignment ss:Vertical="Center"/><Font ss:FontName="Calibri" ss:Size="9" ss:Bold="1" ss:Color="#475569"/><Interior ss:Color="#F1F5F9" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#CBD5E1"/></Borders></Style>
<Style ss:ID="MetaValue"><Alignment ss:Vertical="Center" ss:WrapText="1"/><Font ss:FontName="Calibri" ss:Size="10" ss:Bold="1"/><Interior ss:Color="#FFFFFF" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#CBD5E1"/></Borders></Style>
<Style ss:ID="SummaryLabel"><Alignment ss:Vertical="Center"/><Font ss:FontName="Calibri" ss:Size="9" ss:Bold="1" ss:Color="#475569"/><Interior ss:Color="#ECFDF5" ss:Pattern="Solid"/></Style>
<Style ss:ID="SummaryValue"><Alignment ss:Horizontal="Center" ss:Vertical="Center"/><Font ss:FontName="Calibri" ss:Size="12" ss:Bold="1" ss:Color="#065F46"/><Interior ss:Color="#ECFDF5" ss:Pattern="Solid"/><NumberFormat ss:Format="#,##0"/></Style>
<Style ss:ID="GridHeader"><Alignment ss:Horizontal="Center" ss:Vertical="Center" ss:WrapText="1"/><Font ss:FontName="Calibri" ss:Size="10" ss:Bold="1" ss:Color="#FFFFFF"/><Interior ss:Color="#047857" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#065F46"/><Border ss:Position="Left" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#065F46"/><Border ss:Position="Right" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#065F46"/><Border ss:Position="Top" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#065F46"/></Borders></Style>
<Style ss:ID="TimeCell"><Alignment ss:Vertical="Top" ss:WrapText="1"/><Font ss:FontName="Calibri" ss:Size="9" ss:Bold="1"/><Interior ss:Color="#F8FAFC" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#CBD5E1"/><Border ss:Position="Left" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#CBD5E1"/><Border ss:Position="Right" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#CBD5E1"/><Border ss:Position="Top" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#CBD5E1"/></Borders></Style>
<Style ss:ID="MeetingBlue"><Alignment ss:Vertical="Top" ss:WrapText="1"/><Font ss:FontName="Calibri" ss:Size="9"/><Interior ss:Color="#EFF6FF" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#93C5FD"/><Border ss:Position="Left" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#93C5FD"/><Border ss:Position="Right" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#93C5FD"/><Border ss:Position="Top" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#93C5FD"/></Borders></Style>
<Style ss:ID="MeetingGreen"><Alignment ss:Vertical="Top" ss:WrapText="1"/><Font ss:FontName="Calibri" ss:Size="9"/><Interior ss:Color="#ECFDF5" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#6EE7B7"/><Border ss:Position="Left" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#6EE7B7"/><Border ss:Position="Right" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#6EE7B7"/><Border ss:Position="Top" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#6EE7B7"/></Borders></Style>
<Style ss:ID="EmptyMeeting"><Interior ss:Color="#FFFFFF" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#E2E8F0"/><Border ss:Position="Left" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#E2E8F0"/><Border ss:Position="Right" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#E2E8F0"/><Border ss:Position="Top" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#E2E8F0"/></Borders></Style>
<Style ss:ID="DetailHeader"><Alignment ss:Horizontal="Center" ss:Vertical="Center" ss:WrapText="1"/><Font ss:FontName="Calibri" ss:Size="10" ss:Bold="1" ss:Color="#FFFFFF"/><Interior ss:Color="#1E3A8A" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#1E40AF"/></Borders></Style>
<Style ss:ID="DetailCell"><Alignment ss:Vertical="Center" ss:WrapText="1"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#E2E8F0"/></Borders></Style>
<Style ss:ID="DetailCellAlt"><Alignment ss:Vertical="Center" ss:WrapText="1"/><Interior ss:Color="#F8FAFC" ss:Pattern="Solid"/><Borders><Border ss:Position="Bottom" ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#E2E8F0"/></Borders></Style>
</Styles>
<Worksheet ss:Name="Weekly Schedule"><Table>
<Column ss:AutoFitWidth="0" ss:Width="94"/><Column ss:AutoFitWidth="0" ss:Width="142" ss:Span="5"/>
<Row ss:Height="34">${textCell(schoolLabel, 'Title', { mergeAcross: 6 })}</Row>
<Row ss:Height="24">${textCell(`${viewLabel} schedule · ${resourceName}`, 'Subtitle', { mergeAcross: 6 })}</Row>
<Row ss:Height="8"/>
${metadataRow('School year', context.schoolYearName ?? 'Not specified', 'Academic term', context.termName)}
${metadataRow('Schedule version', `${context.versionLabel}${revisionLabel}`, 'Status', versionStatus)}
${metadataRow('View', viewLabel, 'Selected', resourceName)}
<Row ss:Height="24">${textCell('Details', 'MetaLabel')}${textCell(context.resourceDetail ?? '—', 'MetaValue', { mergeAcross: 2 })}${textCell('Generated', 'MetaLabel')}${textCell(generatedAt, 'MetaValue', { mergeAcross: 1 })}</Row>
<Row ss:Height="26">${textCell('Meetings', 'SummaryLabel')}${numberCell(sortedEntries.length, 'SummaryValue')}${textCell('Weekly minutes', 'SummaryLabel')}${numberCell(weeklyMinutes, 'SummaryValue')}${textCell('Subjects', 'SummaryLabel')}${numberCell(subjectCount, 'SummaryValue')}${textCell('', 'SummaryLabel')}</Row>
<Row ss:Height="8"/>
<Row ss:Height="24">${['Time', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'].map((label) => textCell(label, 'GridHeader')).join('')}</Row>
${weeklyRows}
</Table><WorksheetOptions xmlns="urn:schemas-microsoft-com:office:excel"><Selected/><FreezePanes/><FrozenNoSplit/><SplitHorizontal>10</SplitHorizontal><TopRowBottomPane>10</TopRowBottomPane><ProtectObjects>False</ProtectObjects><ProtectScenarios>False</ProtectScenarios><PageSetup><Layout x:Orientation="Landscape"/><PageMargins x:Bottom="0.5" x:Left="0.3" x:Right="0.3" x:Top="0.5"/></PageSetup><FitToPage/></WorksheetOptions></Worksheet>
<Worksheet ss:Name="Meeting Details"><Table>
<Column ss:Width="78"/><Column ss:Width="64" ss:Span="1"/><Column ss:Width="150"/><Column ss:Width="120"/><Column ss:Width="145"/><Column ss:Width="100"/><Column ss:Width="58"/>
<Row ss:Height="30">${textCell(`${context.schoolName} · Meeting details`, 'Title', { mergeAcross: 7 })}</Row>
<Row ss:Height="22">${textCell(`${context.termName} · ${context.versionLabel}${revisionLabel} · ${viewLabel}: ${resourceName}`, 'Subtitle', { mergeAcross: 7 })}</Row>
<Row ss:Height="8"/>
<Row ss:Height="24">${reportHeaders.map((header) => textCell(header, 'DetailHeader')).join('')}</Row>
${detailRows}
</Table><WorksheetOptions xmlns="urn:schemas-microsoft-com:office:excel"><FreezePanes/><FrozenNoSplit/><SplitHorizontal>4</SplitHorizontal><TopRowBottomPane>4</TopRowBottomPane><ProtectObjects>False</ProtectObjects><ProtectScenarios>False</ProtectScenarios><PageSetup><Layout x:Orientation="Landscape"/><PageMargins x:Bottom="0.5" x:Left="0.3" x:Right="0.3" x:Top="0.5"/></PageSetup><FitToPage/></WorksheetOptions><AutoFilter x:Range="R4C1:R${sortedEntries.length + 4}C8" xmlns="urn:schemas-microsoft-com:office:excel"/></Worksheet>
</Workbook>`;
}

function escapeHtml(value: string | number): string {
  return String(value)
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#039;');
}

export function buildPrintableScheduleHtml(
  entries: TimetableReportEntry[],
  context: ScheduleReportContext,
): string {
  const body = reportRows(entries)
    .map((row) => `<tr>${row.map((cell) => `<td>${escapeHtml(String(cell))}</td>`).join('')}</tr>`)
    .join('');
  return `<!doctype html><html><head><meta charset="utf-8"><title>${escapeHtml(context.schoolName)} timetable</title><style>
body{font-family:Arial,sans-serif;color:#0f172a;margin:28px}h1{font-size:22px;margin:0}p{color:#475569;margin:6px 0 20px}table{border-collapse:collapse;width:100%;font-size:11px}th,td{border:1px solid #cbd5e1;padding:7px;text-align:left}th{background:#f1f5f9;font-weight:700}@page{size:landscape;margin:12mm}
</style></head><body><h1>${escapeHtml(context.schoolName)}</h1><p>${escapeHtml(context.termName)} · ${escapeHtml(context.versionLabel)}</p><table><thead><tr>${reportHeaders.map((header) => `<th>${escapeHtml(header)}</th>`).join('')}</tr></thead><tbody>${body}</tbody></table></body></html>`;
}

export function downloadReportFile(fileName: string, content: string, mimeType: string): void {
  const url = URL.createObjectURL(new Blob([content], { type: mimeType }));
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  URL.revokeObjectURL(url);
}

export function printSchedule(
  entries: TimetableReportEntry[],
  context: ScheduleReportContext,
): void {
  const printWindow = window.open('', '_blank', 'noopener,noreferrer');
  if (!printWindow) throw new Error('Allow pop-ups to open the printable timetable.');
  printWindow.document.write(buildPrintableScheduleHtml(entries, context));
  printWindow.document.close();
  printWindow.focus();
  printWindow.print();
}

export async function downloadSchedulePdf(
  fileName: string,
  entries: TimetableReportEntry[],
  context: ScheduleReportContext,
): Promise<void> {
  const [{ default: jsPDF }, { default: autoTable }] = await Promise.all([
    import('jspdf'),
    import('jspdf-autotable'),
  ]);
  const document = new jsPDF({ orientation: 'landscape', unit: 'pt', format: 'a4' });
  document.setFontSize(16);
  document.text(context.schoolName, 40, 42);
  document.setFontSize(9);
  document.setTextColor(71, 85, 105);
  document.text(`${context.termName} · ${context.versionLabel}`, 40, 60);
  autoTable(document, {
    startY: 76,
    head: [reportHeaders],
    body: reportRows(entries),
    styles: { fontSize: 7.5, cellPadding: 4, textColor: [15, 23, 42] },
    headStyles: { fillColor: [4, 120, 87], textColor: 255 },
    alternateRowStyles: { fillColor: [248, 250, 252] },
    margin: { left: 40, right: 40 },
  });
  document.save(fileName);
}
