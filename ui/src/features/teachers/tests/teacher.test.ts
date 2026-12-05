import { describe, expect, it } from 'vitest';
import { createTeacherSchema, teacherPhotoSchema } from '../schemas/teacher';

describe('teacher form schema', () => {
  it('uses field-specific messages for invalid school selections', () => {
    const result = createTeacherSchema.safeParse({
      school_uuid: '',
      department_uuid: 'stale-option',
      first_name: 'Alex',
      last_name: 'Santos',
      email: '',
    });

    expect(result.error?.flatten().fieldErrors).toMatchObject({
      school_uuid: ['Select a school'],
      department_uuid: ['Select a valid department'],
    });
  });
});

describe('teacher photo schema', () => {
  it('accepts an optional supported portrait image', () => {
    const file = new File(['portrait'], 'teacher.webp', { type: 'image/webp' });

    expect(teacherPhotoSchema.safeParse(file).success).toBe(true);
  });

  it('rejects unsupported image formats', () => {
    const file = new File(['portrait'], 'teacher.gif', { type: 'image/gif' });

    expect(teacherPhotoSchema.safeParse(file).error?.issues[0]?.message).toBe(
      'Use a PNG, JPEG, or WebP image',
    );
  });

  it('rejects photos larger than two megabytes', () => {
    const file = new File([new Uint8Array(2 * 1024 * 1024 + 1)], 'teacher.jpg', {
      type: 'image/jpeg',
    });

    expect(teacherPhotoSchema.safeParse(file).error?.issues[0]?.message).toBe(
      'Photo must be 2 MB or smaller',
    );
  });
});
