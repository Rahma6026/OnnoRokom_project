import { useEffect, useMemo, useRef, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Banknote, RotateCcw } from 'lucide-react';
import { paymentsApi, studentsApi } from '../api/endpoints';
import { extractApiError } from '../api/client';
import { ReceiptModal } from '../components/ReceiptModal';
import { ReversalDialog } from '../components/ReversalDialog';
import { useBranchContext } from '../context/BranchContext';
import { useToast } from '../context/ToastContext';
import { paymentSchema } from '../schemas/validation';
import type { PaymentItemDto, PaymentReceiptDto } from '../types/api';
import { createIdempotencyKey, formatBdt, formatDhakaDateTime } from '../utils/format';

interface PaymentFormValues {
  amount: number;
  note?: string;
}

export function StudentDetailsPage() {
  const { studentId } = useParams<{ studentId: string }>();
  const numericStudentId = Number(studentId);
  const queryClient = useQueryClient();
  const { selectedBranch, selectedBranchId } = useBranchContext();
  const { showSuccess, showError } = useToast();

  const [receipt, setReceipt] = useState<PaymentReceiptDto | null>(null);
  const [reversalTarget, setReversalTarget] = useState<PaymentItemDto | null>(null);
  const [reversalError, setReversalError] = useState<string | null>(null);
  const [paymentIdempotencyKey, setPaymentIdempotencyKey] = useState<string>(() => createIdempotencyKey());
  const paymentLockRef = useRef(false);

  const { data: student, isLoading, isError, error } = useQuery({
    queryKey: ['student', numericStudentId],
    queryFn: () => studentsApi.getDetails(numericStudentId),
    enabled: Number.isInteger(numericStudentId) && numericStudentId > 0,
  });

  const maxDue = student?.outstandingDue ?? 0;
  const schema = useMemo(() => paymentSchema(maxDue), [maxDue]);

  const {
    register,
    handleSubmit,
    watch,
    reset,
    formState: { errors },
  } = useForm<PaymentFormValues>({
    resolver: zodResolver(schema),
    defaultValues: { amount: 0, note: '' },
  });

  const watchedAmount = watch('amount');
  const watchedNote = watch('note');

  // Refresh idempotency key when cashier modifies inputs so a valid retry after editing gets a new key,
  // while rapid double-clicks with unchanged inputs share the exact same Idempotency-Key.
  useEffect(() => {
    setPaymentIdempotencyKey(createIdempotencyKey());
  }, [watchedAmount, watchedNote, selectedBranchId]);

  const payMutation = useMutation({
    mutationFn: (payload: { branchId: number; amount: number; note?: string }) =>
      studentsApi.collectPayment(numericStudentId, payload, paymentIdempotencyKey),
    onSuccess: (createdReceipt) => {
      setReceipt(createdReceipt);
      reset({ amount: 0, note: '' });
      setPaymentIdempotencyKey(createIdempotencyKey());
      void queryClient.invalidateQueries({ queryKey: ['student', numericStudentId] });
      void queryClient.invalidateQueries({ queryKey: ['students'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard'] });
      void queryClient.invalidateQueries({ queryKey: ['collections'] });
      void queryClient.invalidateQueries({ queryKey: ['dues'] });
      showSuccess('Payment collected', `Receipt ${createdReceipt.receiptNumber} issued.`);
    },
    onError: (err) => {
      showError('Payment rejected', extractApiError(err).message);
    },
    onSettled: () => {
      paymentLockRef.current = false;
    },
  });

  const reverseMutation = useMutation({
    mutationFn: ({ paymentId, reason, idempotencyKey }: { paymentId: number; reason: string; idempotencyKey: string }) =>
      paymentsApi.reverse(paymentId, reason, idempotencyKey),
    onSuccess: (res) => {
      setReversalTarget(null);
      setReversalError(null);
      void queryClient.invalidateQueries({ queryKey: ['student', numericStudentId] });
      void queryClient.invalidateQueries({ queryKey: ['students'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard'] });
      void queryClient.invalidateQueries({ queryKey: ['collections'] });
      void queryClient.invalidateQueries({ queryKey: ['dues'] });
      showSuccess(
        'Payment reversed',
        `Receipt ${res.originalReceiptNumber} reversed. Updated due: ${formatBdt(res.updatedOutstandingDue)}.`
      );
    },
    onError: (err) => {
      const msg = extractApiError(err).message;
      setReversalError(msg);
      showError('Reversal failed', msg);
    },
  });

  const onSubmitPayment = (values: PaymentFormValues) => {
    if (!selectedBranchId) {
      showError('Branch required', 'Select an active branch in the top header to receive payments.');
      return;
    }
    if (paymentLockRef.current || payMutation.isPending) return;
    paymentLockRef.current = true;
    payMutation.mutate({
      branchId: selectedBranchId,
      amount: Math.trunc(values.amount),
      note: values.note?.trim() || undefined,
    });
  };

  if (isLoading) {
    return <div className="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500">Loading student details...</div>;
  }

  if (isError || !student) {
    return (
      <div className="space-y-4">
        <Link to="/students" className="inline-flex items-center gap-1 text-sm font-medium text-indigo-600 hover:underline">
          <ArrowLeft className="h-4 w-4" /> Back to Students
        </Link>
        <div className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-sm text-rose-800">
          {isError ? extractApiError(error).message : 'Student record not found.'}
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <Link to="/students" className="inline-flex items-center gap-1 text-xs font-semibold text-indigo-600 hover:underline">
            <ArrowLeft className="h-3.5 w-3.5" /> Back to Student List
          </Link>
          <h1 className="mt-1 text-2xl font-bold text-slate-900">{student.name}</h1>
          <p className="text-sm text-slate-600">
            Mobile: <span className="font-mono font-medium text-slate-800">{student.mobile}</span> • Admitted Branch:{' '}
            <span className="font-medium text-slate-800">{student.branchName}</span> • Program:{' '}
            <span className="font-medium text-slate-800">{student.programName}</span> • Admitted:{' '}
            {formatDhakaDateTime(student.admittedAt)}
          </p>
        </div>
      </div>

      {/* Financial Summary Cards */}
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-6">
        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <p className="text-xs text-slate-500">Course Fees</p>
          <p className="mt-1 text-lg font-bold text-slate-900">{formatBdt(student.totalCourseFee)}</p>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <p className="text-xs text-slate-500">Discount ({student.discountPercentage}%)</p>
          <p className="mt-1 text-lg font-bold text-emerald-700">- {formatBdt(student.discountAmount)}</p>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <p className="text-xs text-slate-500">Total Payable</p>
          <p className="mt-1 text-lg font-bold text-indigo-700">{formatBdt(student.totalPayable)}</p>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <p className="text-xs text-slate-500">Total Received</p>
          <p className="mt-1 text-lg font-bold text-slate-900">{formatBdt(student.totalReceived)}</p>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-4">
          <p className="text-xs text-slate-500">Total Reversed</p>
          <p className="mt-1 text-lg font-bold text-rose-700">{formatBdt(student.totalReversed)}</p>
        </div>
        <div className="rounded-xl border border-amber-200 bg-amber-50/70 p-4">
          <p className="text-xs font-medium text-amber-800">Outstanding Due</p>
          <p className={`mt-1 text-lg font-bold ${student.outstandingDue > 0 ? 'text-amber-800' : 'text-emerald-700'}`}>
            {formatBdt(student.outstandingDue)}
          </p>
        </div>
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        {/* Course-wise Original Fee Breakdown */}
        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs lg:col-span-2">
          <h2 className="text-base font-semibold text-slate-900">Enrolled Courses (Historical Snapshot)</h2>
          <div className="mt-3 overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <thead className="bg-slate-50 text-xs font-semibold text-slate-600 uppercase">
                <tr>
                  <th className="px-3 py-2.5 text-left">Course</th>
                  <th className="px-3 py-2.5 text-right">Original Fee</th>
                  <th className="px-3 py-2.5 text-right">Allocated Discount</th>
                  <th className="px-3 py-2.5 text-right">Net Payable</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {student.courses.map((c) => (
                  <tr key={c.courseId}>
                    <td className="px-3 py-2.5 font-medium text-slate-900">{c.courseName}</td>
                    <td className="px-3 py-2.5 text-right text-slate-700">{formatBdt(c.originalFee)}</td>
                    <td className="px-3 py-2.5 text-right text-emerald-700">- {formatBdt(c.allocatedDiscount)}</td>
                    <td className="px-3 py-2.5 text-right font-semibold text-slate-900">{formatBdt(c.netPayable)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>

        {/* Payment Collection Form */}
        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
          <div className="flex items-center gap-2">
            <Banknote className="h-5 w-5 text-emerald-600" />
            <h2 className="text-base font-semibold text-slate-900">Collect Payment</h2>
          </div>

          <p className="mt-1 text-xs text-slate-500">
            Receiving counter:{' '}
            <span className="font-semibold text-indigo-700">
              {selectedBranch ? `[${selectedBranch.code}] ${selectedBranch.name}` : 'None selected'}
            </span>
          </p>

          {student.outstandingDue <= 0 ? (
            <div className="mt-4 rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-sm text-emerald-800">
              All fees are fully paid. Outstanding due is 0 BDT.
            </div>
          ) : (
            <form onSubmit={handleSubmit(onSubmitPayment)} className="mt-4 space-y-4">
              <div>
                <label htmlFor="pay-amount" className="block text-sm font-medium text-slate-700">
                  Payment Amount (BDT) <span className="text-rose-600">*</span>
                </label>
                <div className="mt-1 flex gap-2">
                  <input
                    id="pay-amount"
                    type="number"
                    min={1}
                    max={student.outstandingDue}
                    step={1}
                    {...register('amount', { valueAsNumber: true })}
                    className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
                  />
                  <button
                    type="button"
                    onClick={() => reset({ amount: student.outstandingDue, note: watchedNote ?? '' })}
                    className="shrink-0 rounded-lg border border-slate-300 px-2.5 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
                  >
                    Full Due
                  </button>
                </div>
                {errors.amount && <p className="mt-1 text-xs text-rose-600">{errors.amount.message}</p>}
              </div>

              <div>
                <label htmlFor="pay-note" className="block text-sm font-medium text-slate-700">
                  Note (Optional)
                </label>
                <input
                  id="pay-note"
                  type="text"
                  placeholder="e.g., 1st installment cash"
                  {...register('note')}
                  className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
                />
                {errors.note && <p className="mt-1 text-xs text-rose-600">{errors.note.message}</p>}
              </div>

              <button
                type="submit"
                disabled={!selectedBranchId || payMutation.isPending}
                className="w-full rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-emerald-700 disabled:cursor-not-allowed disabled:opacity-50"
              >
                {payMutation.isPending ? 'Processing Payment...' : 'Receive Payment & Issue Receipt'}
              </button>
            </form>
          )}
        </section>
      </div>

      {/* Payment History */}
      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
        <h2 className="text-base font-semibold text-slate-900">Payment History ({student.payments.length})</h2>
        {student.payments.length === 0 ? (
          <p className="mt-3 text-sm text-slate-500">No payments collected yet.</p>
        ) : (
          <div className="mt-3 overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <thead className="bg-slate-50 text-xs font-semibold text-slate-600 uppercase">
                <tr>
                  <th className="px-3 py-2.5 text-left">Receipt #</th>
                  <th className="px-3 py-2.5 text-left">Received At (Asia/Dhaka)</th>
                  <th className="px-3 py-2.5 text-left">Receiving Branch</th>
                  <th className="px-3 py-2.5 text-left">Note</th>
                  <th className="px-3 py-2.5 text-right">Amount</th>
                  <th className="px-3 py-2.5 text-center">Status</th>
                  <th className="px-3 py-2.5 text-right">Action</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {student.payments.map((p) => (
                  <tr key={p.id}>
                    <td className="px-3 py-2.5 font-mono font-semibold text-indigo-700">{p.receiptNumber}</td>
                    <td className="px-3 py-2.5 text-xs text-slate-600">{formatDhakaDateTime(p.receivedAt)}</td>
                    <td className="px-3 py-2.5 text-slate-700">{p.branchName}</td>
                    <td className="px-3 py-2.5 text-slate-600">{p.note || '—'}</td>
                    <td className="px-3 py-2.5 text-right font-semibold text-slate-900">{formatBdt(p.amount)}</td>
                    <td className="px-3 py-2.5 text-center">
                      {p.isReversed ? (
                        <span className="inline-flex rounded-full bg-rose-100 px-2.5 py-0.5 text-xs font-semibold text-rose-700">
                          Reversed
                        </span>
                      ) : (
                        <span className="inline-flex rounded-full bg-emerald-100 px-2.5 py-0.5 text-xs font-semibold text-emerald-700">
                          Valid
                        </span>
                      )}
                    </td>
                    <td className="px-3 py-2.5 text-right">
                      {!p.isReversed ? (
                        <button
                          type="button"
                          onClick={() => {
                            setReversalError(null);
                            setReversalTarget(p);
                          }}
                          className="inline-flex items-center gap-1 rounded-lg border border-rose-200 bg-rose-50 px-2.5 py-1 text-xs font-semibold text-rose-700 hover:bg-rose-100"
                        >
                          <RotateCcw className="h-3.5 w-3.5" />
                          Reverse
                        </button>
                      ) : (
                        <span className="text-xs text-slate-400">Reversed</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {/* Reversal History */}
      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
        <h2 className="text-base font-semibold text-slate-900">Reversal History ({student.reversals.length})</h2>
        {student.reversals.length === 0 ? (
          <p className="mt-3 text-sm text-slate-500">No payment reversals recorded.</p>
        ) : (
          <div className="mt-3 overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <thead className="bg-slate-50 text-xs font-semibold text-slate-600 uppercase">
                <tr>
                  <th className="px-3 py-2.5 text-left">Original Receipt #</th>
                  <th className="px-3 py-2.5 text-left">Reversed At (Asia/Dhaka)</th>
                  <th className="px-3 py-2.5 text-left">Original Payment Branch</th>
                  <th className="px-3 py-2.5 text-left">Reason</th>
                  <th className="px-3 py-2.5 text-right">Reversed Amount</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {student.reversals.map((r) => (
                  <tr key={r.id}>
                    <td className="px-3 py-2.5 font-mono font-semibold text-slate-800">{r.originalReceiptNumber}</td>
                    <td className="px-3 py-2.5 text-xs text-slate-600">{formatDhakaDateTime(r.reversedAt)}</td>
                    <td className="px-3 py-2.5 text-slate-700">{r.originalBranchName}</td>
                    <td className="px-3 py-2.5 text-slate-700">{r.reason}</td>
                    <td className="px-3 py-2.5 text-right font-semibold text-rose-700">{formatBdt(r.amount)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <ReceiptModal receipt={receipt} onClose={() => setReceipt(null)} />
      <ReversalDialog
        payment={reversalTarget}
        isSubmitting={reverseMutation.isPending}
        errorMessage={reversalError}
        onClose={() => setReversalTarget(null)}
        onConfirm={async (paymentId, reason, idempotencyKey) => {
          await reverseMutation.mutateAsync({ paymentId, reason, idempotencyKey });
        }}
      />
    </div>
  );
}
