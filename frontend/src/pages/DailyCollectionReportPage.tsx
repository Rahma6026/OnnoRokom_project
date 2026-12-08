import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { Calendar, RefreshCw } from 'lucide-react';
import { branchesApi } from '../api/endpoints';
import { extractApiError } from '../api/client';
import { useBranchContext } from '../context/BranchContext';
import { formatBdt, formatDhakaDateTime, getTodayDhakaInputValue } from '../utils/format';

export function DailyCollectionReportPage() {
  const { branches, selectedBranchId } = useBranchContext();
  const [branchId, setBranchId] = useState<number | null>(selectedBranchId);
  const [date, setDate] = useState<string>(() => getTodayDhakaInputValue());

  useEffect(() => {
    if (branchId === null && selectedBranchId !== null) {
      setBranchId(selectedBranchId);
    }
  }, [branchId, selectedBranchId]);

  const { data, isLoading, isError, error, refetch, isFetching } = useQuery({
    queryKey: ['collections', branchId, date],
    queryFn: () => branchesApi.getDailyCollections(branchId!, date),
    enabled: branchId !== null && Boolean(date),
  });

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Daily Collection Report</h1>
          <p className="mt-1 text-sm text-slate-600">
            Reconciles branch cash collections and reversals on the selected Bangladesh calendar date (Asia/Dhaka).
          </p>
        </div>

        <button
          type="button"
          onClick={() => void refetch()}
          disabled={isFetching || branchId === null}
          className="inline-flex items-center gap-2 rounded-lg border border-slate-300 bg-white px-3.5 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
        >
          <RefreshCw className={`h-4 w-4 ${isFetching ? 'animate-spin' : ''}`} />
          Refresh
        </button>
      </div>

      {/* Filters */}
      <div className="flex flex-wrap items-end gap-4 rounded-2xl border border-slate-200 bg-white p-4 shadow-xs">
        <div className="min-w-[220px]">
          <label htmlFor="report-branch" className="block text-xs font-semibold text-slate-600 uppercase">
            Branch
          </label>
          <select
            id="report-branch"
            value={branchId ?? ''}
            onChange={(e) => setBranchId(Number(e.target.value))}
            className="mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm"
          >
            {branches.map((b) => (
              <option key={b.id} value={b.id}>
                [{b.code}] {b.name}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label htmlFor="report-date" className="block text-xs font-semibold text-slate-600 uppercase">
            Date (Asia/Dhaka)
          </label>
          <div className="relative mt-1">
            <Calendar className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <input
              id="report-date"
              type="date"
              value={date}
              onChange={(e) => setDate(e.target.value)}
              className="rounded-lg border border-slate-300 py-2 pr-3 pl-9 text-sm"
            />
          </div>
        </div>
      </div>

      {isError && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
          <strong>Error loading report:</strong> {extractApiError(error).message}
        </div>
      )}

      {isLoading ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500">
          Loading collection report...
        </div>
      ) : data ? (
        <>
          <div className="grid gap-4 sm:grid-cols-3">
            <div className="rounded-2xl border border-emerald-200 bg-white p-5 shadow-xs">
              <p className="text-xs font-semibold text-slate-500 uppercase">Total Payments Received</p>
              <p className="mt-2 text-2xl font-bold text-emerald-700">{formatBdt(data.totalCollected)}</p>
              <p className="mt-1 text-xs text-slate-500">{data.paymentCount} transaction(s)</p>
            </div>
            <div className="rounded-2xl border border-rose-200 bg-white p-5 shadow-xs">
              <p className="text-xs font-semibold text-slate-500 uppercase">Total Reversed on Date</p>
              <p className="mt-2 text-2xl font-bold text-rose-700">{formatBdt(data.totalReversed)}</p>
              <p className="mt-1 text-xs text-slate-500">{data.reversalCount} reversal(s)</p>
            </div>
            <div className="rounded-2xl border border-indigo-200 bg-indigo-50/40 p-5 shadow-xs">
              <p className="text-xs font-semibold text-indigo-700 uppercase">Net Collection</p>
              <p className="mt-2 text-2xl font-bold text-indigo-900">{formatBdt(data.netCollection)}</p>
              <p className="mt-1 text-xs text-indigo-700">Payments received − Reversals processed</p>
            </div>
          </div>

          {/* Payments table */}
          <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
            <h2 className="text-base font-semibold text-slate-900">
              Payments Received on {data.date} ({data.payments.length})
            </h2>
            {data.payments.length === 0 ? (
              <p className="mt-3 text-sm text-slate-500">No payments recorded for this branch and date.</p>
            ) : (
              <div className="mt-3 overflow-x-auto">
                <table className="min-w-full divide-y divide-slate-200 text-sm">
                  <thead className="bg-slate-50 text-xs font-semibold text-slate-600 uppercase">
                    <tr>
                      <th className="px-3 py-2.5 text-left">Receipt #</th>
                      <th className="px-3 py-2.5 text-left">Student</th>
                      <th className="px-3 py-2.5 text-left">Mobile</th>
                      <th className="px-3 py-2.5 text-left">Timestamp (Asia/Dhaka)</th>
                      <th className="px-3 py-2.5 text-left">Note</th>
                      <th className="px-3 py-2.5 text-center">Current Status</th>
                      <th className="px-3 py-2.5 text-right">Amount</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {data.payments.map((p) => (
                      <tr key={p.paymentId}>
                        <td className="px-3 py-2.5 font-mono font-semibold text-indigo-700">{p.receiptNumber}</td>
                        <td className="px-3 py-2.5 font-medium">
                          <Link to={`/students/${p.studentId}`} className="text-slate-900 hover:text-indigo-700 hover:underline">
                            {p.studentName}
                          </Link>
                        </td>
                        <td className="px-3 py-2.5 font-mono text-xs text-slate-600">{p.studentMobile}</td>
                        <td className="px-3 py-2.5 text-xs text-slate-600">{formatDhakaDateTime(p.receivedAt)}</td>
                        <td className="px-3 py-2.5 text-slate-600">{p.note || '—'}</td>
                        <td className="px-3 py-2.5 text-center">
                          {p.isReversed ? (
                            <span className="rounded-full bg-rose-100 px-2 py-0.5 text-xs font-medium text-rose-700">
                              Later Reversed
                            </span>
                          ) : (
                            <span className="rounded-full bg-emerald-100 px-2 py-0.5 text-xs font-medium text-emerald-700">
                              Active
                            </span>
                          )}
                        </td>
                        <td className="px-3 py-2.5 text-right font-semibold text-slate-900">{formatBdt(p.amount)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          {/* Reversals table */}
          <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
            <h2 className="text-base font-semibold text-slate-900">
              Reversals Processed on {data.date} ({data.reversals.length})
            </h2>
            {data.reversals.length === 0 ? (
              <p className="mt-3 text-sm text-slate-500">No reversals processed for this branch on this date.</p>
            ) : (
              <div className="mt-3 overflow-x-auto">
                <table className="min-w-full divide-y divide-slate-200 text-sm">
                  <thead className="bg-slate-50 text-xs font-semibold text-slate-600 uppercase">
                    <tr>
                      <th className="px-3 py-2.5 text-left">Original Receipt #</th>
                      <th className="px-3 py-2.5 text-left">Student</th>
                      <th className="px-3 py-2.5 text-left">Reversed At (Asia/Dhaka)</th>
                      <th className="px-3 py-2.5 text-left">Reason</th>
                      <th className="px-3 py-2.5 text-right">Amount</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {data.reversals.map((r) => (
                      <tr key={r.reversalId}>
                        <td className="px-3 py-2.5 font-mono font-semibold text-slate-800">{r.originalReceiptNumber}</td>
                        <td className="px-3 py-2.5 font-medium">
                          <Link to={`/students/${r.studentId}`} className="text-slate-900 hover:text-indigo-700 hover:underline">
                            {r.studentName}
                          </Link>
                        </td>
                        <td className="px-3 py-2.5 text-xs text-slate-600">{formatDhakaDateTime(r.reversedAt)}</td>
                        <td className="px-3 py-2.5 text-slate-700">{r.reason}</td>
                        <td className="px-3 py-2.5 text-right font-semibold text-rose-700">- {formatBdt(r.amount)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </>
      ) : null}
    </div>
  );
}
