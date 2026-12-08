import { z } from 'zod';

export const createBranchSchema = z.object({
  name: z.string().trim().min(1, 'Branch name is required').max(150),
  address: z.string().trim().max(300).optional(),
});

export const courseInputSchema = z.object({
  name: z.string().trim().min(1, 'Course name is required').max(200),
  currentFee: z
    .number({ invalid_type_error: 'Fee must be a whole number' })
    .int('Fee must be an integer BDT amount')
    .min(0, 'Fee cannot be negative'),
});

export const createProgramSchema = z.object({
  name: z.string().trim().min(1, 'Program name is required').max(200),
  description: z.string().trim().max(500).optional(),
  courses: z.array(courseInputSchema).min(1, 'Add at least one course'),
});

export const admissionSchema = z.object({
  name: z.string().trim().min(1, 'Student name is required').max(150),
  mobile: z
    .string()
    .trim()
    .regex(/^[0-9+\-\s]{7,20}$/, 'Enter a valid mobile number (7–20 digits)'),
  programId: z.number().int().positive('Select a program'),
  courseIds: z.array(z.number().int().positive()).min(1, 'Select at least one course'),
  discountPercentage: z
    .number({ invalid_type_error: 'Discount must be a number' })
    .min(0, 'Discount cannot be negative')
    .max(100, 'Discount cannot exceed 100%')
    .refine(
      (val) => Math.round(val * 100) === Number((val * 100).toFixed(6)),
      'Discount can have at most 2 decimal places'
    ),
});

export const paymentSchema = (maxDue: number) =>
  z.object({
    amount: z
      .number({ invalid_type_error: 'Amount must be a whole number' })
      .int('Amount must be an integer BDT value')
      .positive('Payment amount must be greater than 0')
      .max(maxDue, `Payment cannot exceed outstanding due (${maxDue.toLocaleString()} BDT)`),
    note: z.string().trim().max(500).optional(),
  });

export const reversalSchema = z.object({
  reason: z.string().trim().min(1, 'Reversal reason is required').max(500),
});
