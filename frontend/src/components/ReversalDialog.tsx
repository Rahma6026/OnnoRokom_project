import { useEffect, useRef, useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { AlertTriangle, X } from 'lucide-react';
import { reversalSchema } from '../schemas/validation';
import type { PaymentItemDto } from '../types/api';
import { createIdempotencyKey, formatBdt, formatDhakaDateTime } from '../utils/format';

interface ReversalDialogProps {
  payment: PaymentItemDto | null;
  isSubmitting: boolean;
  errorMessage: string | null;
  onClose: () => void;
  onConfirm: (paymentId: number, reason: string, idempotencyKey: string) => Promise<void>;
}

interface FormValues {
  reason: string;
}

export function ReversalDialog({
  payment,
  isSubmitting,
  errorMessage,
  onClose,
  onConfirm,
}: ReversalDialogProps) {
  const [idempotencyKey, setIdempotencyKey] = useState<string>(() => createIdempotencyKey());
  const submitLockRef = useRef(false);

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<FormValues>({
    resolver: zodResolver(reversalSchema),
    defaultValues: { reason: '' },
  });

  useEffect(() => {
    if (payment) {
      reset({ reason: '' });
      setIdempotencyKey(createIdempotencyKey());
      submitLockRef.current = false;
    }
  }, [payment, reset]);

  if (!payment) return null;

  const onSubmit = async (values: FormValues) => {
    if (submitLockRef.current || isSubmitting) return;
    submitLockRef.current = true;
    try {
      await onConfirm(payment.id, values.reason.trim(), idempotencyKey);
    } finally {
      submitLockRef.current = false;
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4">
      <div className="w-full max-w-md rounded-2xl bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-4">
          <div className="flex items-center gap-2 text-rose-700">
            <AlertTriangle className="h-5 w-5" />
            <h2 className="text-lg font-semibold">Reverse Payment</h2>
          </div>
          <button
            type="button"
            onClick={onClose}
            disabled={isSubmitting}
            className="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100 disabled:opacity-50"
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4 p-6">
          <div className="rounded-xl border border-amber-200 bg-amber-50 p-3.5 text-sm text-amber-900">
            <p className="font-medium">This action records a permanent reversal event.</p>
            <p className="mt-1 text-xs text-amber-800">
              Receipt <span className="font-mono font-bold">{payment.receiptNumber}</span> ({formatBdt(payment.amount)})
              received at <span className="font-medium">{payment.branchName}</span> on{' '}
              {formatDhakaDateTime(payment.receivedAt)} will remain in the audit log and be offset by this reversal.
            </p>
          </div>

          {errorMessage && (
            <div className="rounded-lg border border-rose-200 bg-rose-50 px-3.5 py-2.5 text-sm text-rose-800">
              {errorMessage}
            </div>
          )}

          <div>
            <label htmlFor="reversal-reason" className="block text-sm font-medium text-slate-700">
              Mandatory Reversal Reason <span className="text-rose-600">*</span>
            </label>
            <textarea
              id="reversal-reason"
              rows={3}
              placeholder="e.g., Cashier entered duplicate amount / wrong student selected"
              {...register('reason')}
              className="mt-1.5 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
            />
            {errors.reason && <p className="mt-1 text-xs text-rose-600">{errors.reason.message}</p>}
          </div>

          <div className="flex justify-end gap-3 pt-2">
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="rounded-lg bg-rose-600 px-4 py-2 text-sm font-medium text-white hover:bg-rose-700 disabled:cursor-not-allowed disabled:opacity-50"
            >
              {isSubmitting ? 'Reversing...' : 'Confirm Reversal'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
