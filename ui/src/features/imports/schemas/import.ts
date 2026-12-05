import { z } from 'zod';

export const importResourceTypeSchema = z.enum([
  'departments',
  'subjects',
  'sections',
  'rooms',
  'teachers',
]);
export type ImportResourceType = z.infer<typeof importResourceTypeSchema>;

export const importSetupSchema = z.object({ resource_type: importResourceTypeSchema });
export const csvFileSchema = z
  .instanceof(File)
  .refine((file) => file.size <= 5 * 1024 * 1024, 'CSV file must be 5 MB or smaller')
  .refine(
    (file) => file.name.toLowerCase().endsWith('.csv') || file.type === 'text/csv',
    'Choose a CSV file',
  );

const email = z.union([z.literal(''), z.email('Enter a valid email address')]);

export const importRowSchemas = {
  departments: z.object({
    name: z.string().trim().min(2, 'Name is required').max(150),
    code: z.string().trim().max(40).default(''),
  }),
  subjects: z.object({
    code: z.string().trim().min(1, 'Code is required').max(40),
    name: z.string().trim().min(2, 'Name is required').max(150),
    department_code: z.string().trim().max(40).default(''),
    required_room_type: z.string().trim().max(100).default(''),
    color: z.union([z.literal(''), z.string().regex(/^#[0-9A-Fa-f]{6}$/, 'Use #RRGGBB')]),
  }),
  sections: z.object({
    code: z.string().trim().max(40).default(''),
    name: z.string().trim().min(1, 'Name is required').max(150),
    grade_level: z.coerce.number().int().min(7).max(12),
    student_count: z.coerce.number().int().min(0).max(500),
  }),
  rooms: z.object({
    code: z.string().trim().min(1, 'Code is required').max(40),
    name: z.string().trim().min(2, 'Name is required').max(150),
    room_type: z.string().trim().min(2, 'Room type is required').max(100),
    capacity: z.coerce.number().int().min(1).max(1000),
  }),
  teachers: z.object({
    employee_number: z.string().trim().min(1, 'Employee number is required').max(80),
    first_name: z.string().trim().min(1, 'First name is required').max(100),
    middle_name: z.string().trim().max(100).default(''),
    last_name: z.string().trim().min(1, 'Last name is required').max(100),
    email,
    department_code: z.string().trim().max(40).default(''),
  }),
} satisfies Record<ImportResourceType, z.ZodType>;

export interface ImportValidationError {
  row_number: number;
  field_name: string | null;
  message: string;
  row_data: Record<string, string>;
}

export function validateImportRows(
  type: ImportResourceType,
  rows: Record<string, string>[],
): ImportValidationError[] {
  const schema = importRowSchemas[type];
  return rows.flatMap((row, index) => {
    const result = schema.safeParse(row);
    if (result.success) return [];
    return result.error.issues.map((issue) => ({
      row_number: index + 2,
      field_name: issue.path.length ? String(issue.path[0]) : null,
      message: issue.message,
      row_data: row,
    }));
  });
}

export const importTemplates: Record<ImportResourceType, string> = {
  departments: 'name,code\nMathematics,MATH\nScience,SCI',
  subjects:
    'code,name,department_code,required_room_type,color\nMATH-7,Mathematics 7,MATH,,#2563EB',
  sections: 'code,name,grade_level,student_count\nG7-RIZAL,Rizal,7,40',
  rooms: 'code,name,room_type,capacity\nROOM-101,Room 101,Standard Classroom,45',
  teachers:
    'employee_number,first_name,middle_name,last_name,email,department_code\nT-001,Juan,,Dela Cruz,juan@example.edu.ph,MATH',
};
