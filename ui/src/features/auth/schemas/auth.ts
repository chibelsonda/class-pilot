import { z } from 'zod';

const emailSchema = z
  .string({ error: 'Email address is required' })
  .trim()
  .min(1, 'Email address is required')
  .email('Enter a valid email address');

const requiredPasswordSchema = z
  .string({ error: 'Password is required' })
  .min(1, 'Password is required');

const newPasswordSchema = requiredPasswordSchema
  .min(8, 'Password must be at least 8 characters')
  .max(128, 'Password must be 128 characters or fewer');

export const signInSchema = z.object({
  email: emailSchema,
  password: requiredPasswordSchema,
});

export const signUpSchema = z.object({
  email: emailSchema,
  password: newPasswordSchema,
  display_name: z
    .string({ error: 'Name is required' })
    .trim()
    .min(1, 'Name is required')
    .min(2, 'Name must be at least 2 characters')
    .max(100, 'Name must be 100 characters or fewer'),
});

export const resetPasswordSchema = z.object({
  email: emailSchema,
});

export const updatePasswordSchema = z
  .object({
    password: newPasswordSchema,
    password_confirmation: z
      .string({ error: 'Confirm your password' })
      .min(1, 'Confirm your password'),
  })
  .refine((value) => value.password === value.password_confirmation, {
    message: 'Passwords do not match',
    path: ['password_confirmation'],
  });
