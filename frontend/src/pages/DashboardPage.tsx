import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import {
  ArrowRight,
  ClipboardList,
  FileBarChart2,
  RefreshCw,
  Settings,
  UserPlus,
  Users,
  Wallet,
} from 'lucide-react';
import { branchesApi } from '../api/endpoints';
import { extractApiError } from '../api/client';
import { useBranchContext } from '../context/BranchContext';
import { formatBdt, getTodayDhakaInputValue } from '../utils/format';

export function DashboardPage() {
  const { selectedBranch, selectedBranchId } = useBranchContext();
  const todayDhaka = getTodayDhakaInputValue();

  const { data, isLoading, isError, error, refetch, isFetching } = useQuery({
    queryKey: ['dashboard', selectedBranchId, todayDhaka],
    queryFn: () => branchesApi.getDashboard(selectedBranchId!, todayDhaka),
    enabled: selectedBranchId !== null,
  });

  if (!selectedBranch) {
    return (
      <div className="rounded-2xl border border-slate-200 bg-white p-8 text-center shadow-xs">
        <h1 className="text-xl font-bold text-slate-900">Welcome to OnnoRokom Training Institute</h1>
        <p className="mt-2 text-sm text-slate-600">
          No branch is selected yet. Create a branch and training programs in Setup to begin admissions and fee collection.
        </p>
        <Link
          to="/setup"
          className="mt-5 inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2.5 text-sm font-medium text-white hover:bg-indigo-700"
        >
          <Settings className="h-4 w-4" />
          Go to Setup
        </Link>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Branch Dashboard</h1>
          <p className="mt-1 text-sm text-slate-600">
            Active Branch:{' '}
            <span className="font-semibold text-indigo-700">
              [{selectedBranch.code}] {selectedBranch.name}
            </span>{' '}
            • Business Date (Asia/Dhaka): <span className="font-medium">{todayDhaka}</span>
          </p>
        </div>

        <button
          type="button"
          onClick={() => void refetch()}
          disabled={isFetching}
          className="inline-flex items-center gap-2 rounded-lg border border-slate-300 bg-white px-3.5 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-50"
        >
          <RefreshCw className={`h-4 w-4 ${isFetching ? 'animate-spin' : ''}`} />
          Refresh
        </button>
      </div>

      {isError && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
          <strong>Failed to load dashboard:</strong> {extractApiError(error).message}
        </div>
      )}

      {isLoading ? (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {[1, 2, 3, 4].map((i) => (
            <div key={i} className="h-28 animate-pulse rounded-2xl border border-slate-200 bg-white p-5" />
          ))}
        </div>
      ) : data ? (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
              <div className="flex items-center justify-between text-xs font-semibold tracking-wide text-slate-500 uppercase">
                <span>Total Students</span>
                <Users className="h-4 w-4 text-indigo-600" />
              </div>
              <p className="mt-3 text-3xl font-bold text-slate-900">{data.totalStudents}</p>
              <p className="mt-1 text-xs text-slate-500">Admitted at this branch</p>
            </div>

            <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
              <div className="flex items-center justify-between text-xs font-semibold tracking-wide text-slate-500 uppercase">
                <span>Outstanding Dues</span>
                <Wallet className="h-4 w-4 text-amber-600" />
              </div>
              <p className="mt-3 text-2xl font-bold text-amber-700">{formatBdt(data.totalOutstandingDues)}</p>
              <p className="mt-1 text-xs text-slate-500">Across all branch admissions</p>
            </div>

            <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
              <div className="flex items-center justify-between text-xs font-semibold tracking-wide text-slate-500 uppercase">
                <span>Today&apos;s Collection</span>
                <FileBarChart2 className="h-4 w-4 text-emerald-600" />
              </div>
              <p className="mt-3 text-2xl font-bold text-emerald-700">{formatBdt(data.todaysCollection)}</p>
              <p className="mt-1 text-xs text-slate-500">{data.todaysPaymentCount} payment(s) today</p>
            </div>

            <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
              <div className="flex items-center justify-between text-xs font-semibold tracking-wide text-slate-500 uppercase">
                <span>Today&apos;s Reversals</span>
                <ClipboardList className="h-4 w-4 text-rose-600" />
              </div>
              <p className="mt-3 text-2xl font-bold text-rose-700">{formatBdt(data.todaysReversalAmount)}</p>
              <p className="mt-1 text-xs text-slate-500">
                {data.todaysReversalCount} reversal(s) • Net: {formatBdt(data.todaysNetCollection)}
              </p>
            </div>
          </div>

          <div className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
            <h2 className="text-base font-semibold text-slate-900">Quick Cashier &amp; Admin Actions</h2>
            <div className="mt-4 grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
              <Link
                to="/admissions/new"
                className="flex items-center justify-between rounded-xl border border-slate-200 p-4 transition hover:border-indigo-300 hover:bg-indigo-50/40"
              >
                <div className="flex items-center gap-3">
                  <UserPlus className="h-5 w-5 text-indigo-600" />
                  <div>
                    <p className="text-sm font-semibold text-slate-900">New Student Admission</p>
                    <p className="text-xs text-slate-500">Enroll &amp; calculate fee discount</p>
                  </div>
                </div>
                <ArrowRight className="h-4 w-4 text-slate-400" />
              </Link>

              <Link
                to="/students"
                className="flex items-center justify-between rounded-xl border border-slate-200 p-4 transition hover:border-indigo-300 hover:bg-indigo-50/40"
              >
                <div className="flex items-center gap-3">
                  <Users className="h-5 w-5 text-emerald-600" />
                  <div>
                    <p className="text-sm font-semibold text-slate-900">Collect Installment</p>
                    <p className="text-xs text-slate-500">Search students &amp; issue receipt</p>
                  </div>
                </div>
                <ArrowRight className="h-4 w-4 text-slate-400" />
              </Link>

              <Link
                to="/reports/collections"
                className="flex items-center justify-between rounded-xl border border-slate-200 p-4 transition hover:border-indigo-300 hover:bg-indigo-50/40"
              >
                <div className="flex items-center gap-3">
                  <FileBarChart2 className="h-5 w-5 text-sky-600" />
                  <div>
                    <p className="text-sm font-semibold text-slate-900">Daily Collection Report</p>
                    <p className="text-xs text-slate-500">Reconcile today&apos;s cash counter</p>
                  </div>
                </div>
                <ArrowRight className="h-4 w-4 text-slate-400" />
              </Link>

              <Link
                to="/reports/dues"
                className="flex items-center justify-between rounded-xl border border-slate-200 p-4 transition hover:border-indigo-300 hover:bg-indigo-50/40"
              >
                <div className="flex items-center gap-3">
                  <ClipboardList className="h-5 w-5 text-amber-600" />
                  <div>
                    <p className="text-sm font-semibold text-slate-900">Branch Due Report</p>
                    <p className="text-xs text-slate-500">Program-grouped student dues</p>
                  </div>
                </div>
                <ArrowRight className="h-4 w-4 text-slate-400" />
              </Link>

              <Link
                to="/setup"
                className="flex items-center justify-between rounded-xl border border-slate-200 p-4 transition hover:border-indigo-300 hover:bg-indigo-50/40"
              >
                <div className="flex items-center gap-3">
                  <Settings className="h-5 w-5 text-slate-600" />
                  <div>
                    <p className="text-sm font-semibold text-slate-900">Branches &amp; Programs</p>
                    <p className="text-xs text-slate-500">Manage branches, programs &amp; fees</p>
                  </div>
                </div>
                <ArrowRight className="h-4 w-4 text-slate-400" />
              </Link>
            </div>
          </div>
        </>
      ) : null}
    </div>
  );
}
