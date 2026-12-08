import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { ChevronDown, ChevronRight, RefreshCw } from 'lucide-react';
import { branchesApi, programsApi } from '../api/endpoints';
import { extractApiError } from '../api/client';
import { useBranchContext } from '../context/BranchContext';
import { formatBdt } from '../utils/format';

export function BranchDueReportPage() {
  const { branches, selectedBranchId } = useBranchContext();
  const [branchId, setBranchId] = useState<number | null>(selectedBranchId);
  const [programId, setProgramId] = useState<number | undefined>(undefined);
  const [expandedPrograms, setExpandedPrograms] = useState<Record<number, boolean>>({});

  useEffect(() => {
    if (branchId === null && selectedBranchId !== null) {
      setBranchId(selectedBranchId);
    }
  }, [branchId, selectedBranchId]);

  const { data: programs = [] } = useQuery({
    queryKey: ['programs'],
    queryFn: programsApi.getAll,
  });

  const { data, isLoading, isError, error, refetch, isFetching } = useQuery({
    queryKey: ['dues', branchId, programId ?? null],
    queryFn: () => branchesApi.getBranchDues(branchId!, programId),
    enabled: branchId !== null,
  });

  const toggleProgram = (id: number) => {
    setExpandedPrograms((prev) => ({ ...prev, [id]: !prev[id] }));
  };

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Branch Due Report (Grouped by Program)</h1>
          <p className="mt-1 text-sm text-slate-600">
            Live outstanding dues for students admitted at the selected branch. Zero-due students are automatically excluded.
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
          <label htmlFor="due-branch" className="block text-xs font-semibold text-slate-600 uppercase">
            Admitted Branch
          </label>
          <select
            id="due-branch"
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

        <div className="min-w-[240px]">
          <label htmlFor="due-program" className="block text-xs font-semibold text-slate-600 uppercase">
            Filter by Program (Optional)
          </label>
          <select
            id="due-program"
            value={programId ?? ''}
            onChange={(e) => setProgramId(e.target.value ? Number(e.target.value) : undefined)}
            className="mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm"
          >
            <option value="">All Programs</option>
            {programs.map((p) => (
              <option key={p.id} value={p.id}>
                {p.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      {isError && (
        <div className="rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
          <strong>Error loading due report:</strong> {extractApiError(error).message}
        </div>
      )}

      {isLoading ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500">
          Loading branch due report...
        </div>
      ) : data ? (
        <>
          <div className="grid gap-4 sm:grid-cols-3">
            <div className="rounded-2xl border border-amber-200 bg-amber-50/50 p-5 shadow-xs">
              <p className="text-xs font-semibold text-amber-800 uppercase">Branch Total Outstanding Due</p>
              <p className="mt-2 text-2xl font-bold text-amber-900">{formatBdt(data.totalDue)}</p>
            </div>
            <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
              <p className="text-xs font-semibold text-slate-500 uppercase">Students with Due</p>
              <p className="mt-2 text-2xl font-bold text-slate-900">{data.totalStudentsWithDue}</p>
            </div>
            <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-xs">
              <p className="text-xs font-semibold text-slate-500 uppercase">Programs with Due</p>
              <p className="mt-2 text-2xl font-bold text-slate-900">{data.programs.length}</p>
            </div>
          </div>

          {data.programs.length === 0 ? (
            <div className="rounded-2xl border border-emerald-200 bg-emerald-50 p-6 text-sm text-emerald-800">
              No outstanding dues found for the selected branch/program filter.
            </div>
          ) : (
            <div className="space-y-3">
              {data.programs.map((group) => {
                const isExpanded = expandedPrograms[group.programId] ?? true;
                return (
                  <div key={group.programId} className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-xs">
                    <button
                      type="button"
                      onClick={() => toggleProgram(group.programId)}
                      className="flex w-full flex-wrap items-center justify-between gap-4 bg-slate-50 px-5 py-4 text-left hover:bg-slate-100/70"
                    >
                      <div className="flex items-center gap-2.5">
                        {isExpanded ? (
                          <ChevronDown className="h-5 w-5 text-slate-500" />
                        ) : (
                          <ChevronRight className="h-5 w-5 text-slate-500" />
                        )}
                        <div>
                          <h2 className="text-base font-semibold text-slate-900">{group.programName}</h2>
                          <p className="text-xs text-slate-500">{group.studentCount} student(s) with outstanding balance</p>
                        </div>
                      </div>

                      <div className="flex flex-wrap items-center gap-5 text-xs sm:text-sm">
                        <div>
                          <span className="text-slate-500">Payable: </span>
                          <span className="font-semibold text-slate-900">{formatBdt(group.totalPayable)}</span>
                        </div>
                        <div>
                          <span className="text-slate-500">Received: </span>
                          <span className="font-semibold text-emerald-700">{formatBdt(group.totalReceived)}</span>
                        </div>
                        <div>
                          <span className="text-slate-500">Reversed: </span>
                          <span className="font-semibold text-rose-700">{formatBdt(group.totalReversed)}</span>
                        </div>
                        <div>
                          <span className="text-slate-500">Due: </span>
                          <span className="font-bold text-amber-700">{formatBdt(group.totalDue)}</span>
                        </div>
                      </div>
                    </button>

                    {isExpanded && (
                      <div className="overflow-x-auto border-t border-slate-200">
                        <table className="min-w-full divide-y divide-slate-100 text-sm">
                          <thead className="bg-white text-xs font-semibold text-slate-500 uppercase">
                            <tr>
                              <th className="px-5 py-2.5 text-left">Student Name</th>
                              <th className="px-5 py-2.5 text-left">Mobile</th>
                              <th className="px-5 py-2.5 text-right">Payable</th>
                              <th className="px-5 py-2.5 text-right">Received</th>
                              <th className="px-5 py-2.5 text-right">Reversed</th>
                              <th className="px-5 py-2.5 text-right">Outstanding Due</th>
                              <th className="px-5 py-2.5 text-right">Action</th>
                            </tr>
                          </thead>
                          <tbody className="divide-y divide-slate-100">
                            {group.students.map((st) => (
                              <tr key={st.studentId} className="hover:bg-slate-50/70">
                                <td className="px-5 py-2.5 font-medium text-slate-900">{st.studentName}</td>
                                <td className="px-5 py-2.5 font-mono text-xs text-slate-600">{st.mobile}</td>
                                <td className="px-5 py-2.5 text-right text-slate-700">{formatBdt(st.totalPayable)}</td>
                                <td className="px-5 py-2.5 text-right text-emerald-700">{formatBdt(st.totalReceived)}</td>
                                <td className="px-5 py-2.5 text-right text-rose-700">{formatBdt(st.totalReversed)}</td>
                                <td className="px-5 py-2.5 text-right font-bold text-amber-700">{formatBdt(st.due)}</td>
                                <td className="px-5 py-2.5 text-right">
                                  <Link
                                    to={`/students/${st.studentId}`}
                                    className="text-xs font-semibold text-indigo-600 hover:underline"
                                  >
                                    Collect
                                  </Link>
                                </td>
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          )}
        </>
      ) : null}
    </div>
  );
}
