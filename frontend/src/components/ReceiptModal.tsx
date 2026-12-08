import { Printer, X, CheckCircle2 } from 'lucide-react';
import type { PaymentReceiptDto } from '../types/api';
import { formatBdt, formatDhakaDateTime } from '../utils/format';

interface ReceiptModalProps {
  receipt: PaymentReceiptDto | null;
  onClose: () => void;
}

export function ReceiptModal({ receipt, onClose }: ReceiptModalProps) {
  if (!receipt) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4">
      <div className="w-full max-w-lg rounded-2xl bg-white shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-200 px-6 py-4 print:hidden">
          <div className="flex items-center gap-2 text-emerald-700">
            <CheckCircle2 className="h-5 w-5" />
            <h2 className="text-lg font-semibold">Payment Receipt</h2>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100 hover:text-slate-700"
            aria-label="Close receipt"
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        <div className="space-y-5 p-6">
          <div className="rounded-xl border border-dashed border-slate-300 bg-slate-50 p-4 text-center">
            <p className="text-xs font-semibold tracking-wider text-slate-500 uppercase">
              OnnoRokom Training Institute
            </p>
            <p className="mt-1 text-sm font-medium text-slate-700">
              {receipt.branchName} (Branch #{receipt.branchCode})
            </p>
            <div className="mt-3">
              <span className="text-xs text-slate-500 uppercase">Receipt Number</span>
              <p className="font-mono text-2xl font-bold tracking-widest text-indigo-700">
                {receipt.receiptNumber}
              </p>
            </div>
            <p className="mt-1 text-xs text-slate-500">
              Received (Asia/Dhaka): {formatDhakaDateTime(receipt.receivedAt)}
            </p>
          </div>

          <dl className="grid grid-cols-2 gap-y-2.5 text-sm">
            <dt className="text-slate-500">Student Name</dt>
            <dd className="text-right font-medium text-slate-900">{receipt.studentName}</dd>

            <dt className="text-slate-500">Mobile</dt>
            <dd className="text-right font-medium text-slate-900">{receipt.studentMobile}</dd>

            <dt className="text-slate-500">Program</dt>
            <dd className="text-right font-medium text-slate-900">{receipt.programName}</dd>

            {receipt.note && (
              <>
                <dt className="text-slate-500">Note</dt>
                <dd className="text-right text-slate-700">{receipt.note}</dd>
              </>
            )}
          </dl>

          <div className="space-y-2 rounded-xl border border-slate-200 bg-white p-4 text-sm">
            <div className="flex justify-between">
              <span className="text-slate-600">Amount Received Now</span>
              <span className="text-base font-bold text-emerald-700">{formatBdt(receipt.amount)}</span>
            </div>
            <div className="flex justify-between border-t border-slate-100 pt-2">
              <span className="text-slate-500">Total Payable</span>
              <span className="font-medium text-slate-800">{formatBdt(receipt.totalPayable)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-slate-500">Total Paid to Date</span>
              <span className="font-medium text-slate-800">{formatBdt(receipt.totalPaidAfterPayment)}</span>
            </div>
            <div className="flex justify-between border-t border-slate-100 pt-2">
              <span className="font-medium text-slate-700">Remaining Outstanding Due</span>
              <span className={`font-bold ${receipt.remainingDue > 0 ? 'text-amber-700' : 'text-emerald-700'}`}>
                {formatBdt(receipt.remainingDue)}
              </span>
            </div>
          </div>
        </div>

        <div className="flex items-center justify-end gap-3 border-t border-slate-200 px-6 py-4 print:hidden">
          <button
            type="button"
            onClick={() => window.print()}
            className="inline-flex items-center gap-2 rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            <Printer className="h-4 w-4" />
            Print Receipt
          </button>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700"
          >
            Done
          </button>
        </div>
      </div>
    </div>
  );
}
