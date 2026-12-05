import { describe, expect, it } from 'vitest';
import { resetPasswordSchema, signInSchema, signUpSchema, updatePasswordSchema } from './auth';

function messages(result: ReturnType<typeof signInSchema.safeParse>): string[] {
  return result.success ? [] : result.error.issues.map((issue) => issue.message);
}

describe('authentication schemas', () => {
  it('returns user-facing required messages for an untouched sign-in form', () => {
    const result = signInSchema.safeParse({});

    expect(messages(result)).toEqual(['Email address is required', 'Password is required']);
  });

  it('distinguishes an invalid email from a missing email', () => {
    const result = resetPasswordSchema.safeParse({ email: 'not-an-email' });

    expect(result.success).toBe(false);
    if (!result.success) {
      expect(result.error.issues.map((issue) => issue.message)).toEqual([
        'Enter a valid email address',
      ]);
    }
  });

  it('requires sign-up fields and enforces the new-password policy', () => {
    const missing = signUpSchema.safeParse({});
    const shortPassword = signUpSchema.safeParse({
      display_name: 'Test Teacher',
      email: 'teacher@example.test',
      password: 'short',
    });

    expect(missing.success).toBe(false);
    if (!missing.success) {
      expect(missing.error.issues.map((issue) => issue.message)).toEqual([
        'Email address is required',
        'Password is required',
        'Name is required',
      ]);
    }
    expect(shortPassword.success).toBe(false);
    if (!shortPassword.success) {
      expect(shortPassword.error.issues[0]?.message).toBe('Password must be at least 8 characters');
    }
  });

  it('requires and matches password confirmation during recovery', () => {
    const missingConfirmation = updatePasswordSchema.safeParse({
      password: 'valid-password',
    });
    const mismatch = updatePasswordSchema.safeParse({
      password: 'valid-password',
      password_confirmation: 'different-password',
    });

    expect(missingConfirmation.success).toBe(false);
    if (!missingConfirmation.success) {
      expect(missingConfirmation.error.issues[0]?.message).toBe('Confirm your password');
    }
    expect(mismatch.success).toBe(false);
    if (!mismatch.success) {
      expect(mismatch.error.issues[0]?.message).toBe('Passwords do not match');
    }
  });
});
