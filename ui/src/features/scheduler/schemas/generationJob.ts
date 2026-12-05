import { z } from 'zod';

export const finalizeGenerationJobSchema = z.object({
  confirm: z.boolean().refine((value) => value, {
    message: 'Confirm that you reviewed the solver result',
  }),
});

export type FinalizeGenerationJobValues = z.infer<typeof finalizeGenerationJobSchema>;
