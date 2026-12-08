import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { ChevronLeft, ChevronRight, Search, UserPlus } from 'lucide-react';
import { studentsApi } from '../api/endpoints';
import { extractApiError } from '../api/client';
import { useBranchContext } from '../context/BranchContext';
import { formatBdt, formatDhakaDate } from '../utils/format';

export function StudentListPage() {
  const { selectedBranch, selectedBranchId } = useBranchContext();
  const [searchInput, setSearchInput] = useState('');
  const [activeBranchOnly, setActiveBranchOnly] = useState(false);
  const [page, setPage] = useState(1);
  const pageSize = 15;

  const { data, isLoading, isError, error } = useQuery({
    queryKey: ['students', searchInput.trim(), activeBranchOnly ? selectedBranchId : null, page, pageSize],
    queryFn: () =>
      studentsApi.list({
        search: searchInput.trim() || undefined,
        branchId: activeBranchOnly && selectedBranchId ? selectedBranchId : undefined,
        page,
        pageSize,
      }),
  });

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Students &amp; Fee Collection</h1>
          <p className="mt-1 text-sm text-slate-600">
            Search by student name or mobile number. Open a student to collect installments or manage reversals.
          </p>
        </div>
        <Link
          to="/admissions/new"
          className="inline-flex items-center gap-2 rounded-xl bg-indigo-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700"
        >
          <UserPlus className="h-4 w-4" />
          New Admission
        </Link>
      </div>

      {/* Filters */}
      <div className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-slate-200 bg-white p-4 shadow-xs">
        <div className="relative min-w-[260px] flex-1">
          <Search className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            type="text"
            value={searchInput}
            onChange={(e) => {
              setSearchInput(e.target.value);
              setPage(1);
            }}
            placeholder="Search by student name or mobile number..."
            className="w-full rounded-lg border border-slate-300 py-2 pr-3 pl-9 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
          />
        </div>

        <label className="flex cursor-pointer items-center gap-2 text-sm text-slate-700">
          <input
            type="checkbox"
            checked={activeBranchOnly}
            onChange={(e) => {
              setActiveBranchOnly(e.target.checked);
              setPage(1);
            }}
            className="h-4 w-4 rounded border-slate-300 text-indigo-600"
          />
          <span>
            Admitted in {selectedBranch ? selectedBranch.name : 'selected branch'} only
          </span>
        </label>
      </div>

      {isError && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
          <strong>Error loading students:</strong> {extractApiError(error).message}
        </div>
      )}

      {/* Table */}
      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-xs">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-slate-200 text-left text-sm">
            <thead className="bg-slate-50 text-xs font-semibold tracking-wider text-slate-600 uppercase">
              <tr>
                <th className="px-4 py-3.5">Student</th>
                <th className="px-4 py-3.5">Mobile</th>
                <th className="px-4 py-3.5">Admitted Branch</th>
                <th className="px-4 py-3.5">Program</th>
                <th className="px-4 py-3.5 text-right">Payable</th>
                <th className="px-4 py-3.5 text-right">Paid</th>
                <th className="px-4 py-3.5 text-right">Due</th>
                <th className="px-4 py-3.5">Admission Date</th>
                <th className="px-4 py-3.5 text-right">Action</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {isLoading ? (
                <tr>
                  <td colSpan={9} className="px-4 py-10 text-center text-slate-500">
                    Loading students...
                  </td>
                </tr>
              ) : !data || data.items.length === 0 ? (
                <tr>
                  <td colSpan={9} className="px-4 py-10 text-center text-slate-500">
                    No matching students found.
                  </td>
                </tr>
              ) : (
                data.items.map((student) => (
                  <tr key={student.studentId} className="hover:bg-slate-50/70">
                    <td className="px-4 py-3 font-medium text-slate-900">{student.name}</td>
                    <td className="px-4 py-3 font-mono text-xs text-slate-700">{student.mobile}</td>
                    <td className="px-4 py-3 text-slate-700">{student.branchName}</td>
                    <td className="px-4 py-3 text-slate-700">{student.programName}</td>
                    <td className="px-4 py-3 text-right font-medium text-slate-900">
                      {formatBdt(student.totalPayable)}
                    </td>
                    <td className="px-4 py-3 text-right font-medium text-emerald-700">
                      {formatBdt(student.totalPaid)}
                    </td>
                    <td className="px-4 py-3 text-right font-semibold">
                      <span className={student.due > 0 ? 'text-amber-700' : 'text-emerald-700'}>
                        {formatBdt(student.due)}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-xs text-slate-600">{formatDhakaDate(student.admittedAt)}</td>
                    <td className="px-4 py-3 text-right">
                      <Link
                        to={`/students/${student.studentId}`}
                        className="inline-flex rounded-lg bg-indigo-50 px-3 py-1.5 text-xs font-semibold text-indigo-700 hover:bg-indigo-100"
                      >
                        Details / Pay
                      </Link>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>

        {/* Pagination */}
        {data && data.totalPages > 1 && (
          <div className="flex items-center justify-between border-t border-slate-200 px-4 py-3 text-xs text-slate-600">
            <span>
              Page {data.page} of {data.totalPages} ({data.totalCount} total students)
            </span>
            <div className="flex items-center gap-2">
              <button
                type="button"
                disabled={page <= 1}
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                className="inline-flex items-center gap-1 rounded-md border border-slate-300 px-2.5 py-1 hover:bg-slate-50 disabled:opacity-50"
              >
                <ChevronLeft className="h-3.5 w-3.5" />
                Prev
              </button>
              <button
                type="button"
                disabled={page >= data.totalPages}
                onClick={() => setPage((p) => p + 1)}
                className="inline-flex items-center gap-1 rounded-md border border-slate-300 px-2.5 py-1 hover:bg-slate-50 disabled:opacity-50"
              >
                Next
                <ChevronRight className="h-3.5 w-3.5" />
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
