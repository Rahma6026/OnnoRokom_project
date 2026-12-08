import { useEffect, useMemo, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Calculator, UserPlus } from 'lucide-react';
import { programsApi, studentsApi } from '../api/endpoints';
import { extractApiError } from '../api/client';
import { useBranchContext } from '../context/BranchContext';
import { useToast } from '../context/ToastContext';
import { admissionSchema } from '../schemas/validation';
import { calculateAdmissionPreview, formatBdt } from '../utils/format';

interface AdmissionFormValues {
  name: string;
  mobile: string;
  programId: number;
  courseIds: number[];
  discountPercentage: number;
}

export function AdmissionPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { selectedBranch, selectedBranchId } = useBranchContext();
  const { showSuccess, showError } = useToast();
  const submitLockRef = useRef(false);

  const { data: programs = [], isLoading: programsLoading } = useQuery({
    queryKey: ['programs'],
    queryFn: programsApi.getAll,
  });

  const {
    register,
    watch,
    setValue,
    handleSubmit,
    formState: { errors },
  } = useForm<AdmissionFormValues>({
    resolver: zodResolver(admissionSchema),
    defaultValues: {
      name: '',
      mobile: '',
      programId: 0,
      courseIds: [],
      discountPercentage: 0,
    },
  });

  const selectedProgramId = watch('programId');
  const selectedCourseIds = watch('courseIds');
  const discountPercentage = watch('discountPercentage');

  useEffect(() => {
    if (programs.length > 0 && !selectedProgramId) {
      setValue('programId', programs[0].id);
    }
  }, [programs, selectedProgramId, setValue]);

  const activeProgram = useMemo(
    () => programs.find((p) => p.id === Number(selectedProgramId)) ?? null,
    [programs, selectedProgramId]
  );

  const selectedCourses = useMemo(() => {
    if (!activeProgram) return [];
    const set = new Set(selectedCourseIds.map(Number));
    return activeProgram.courses.filter((c) => set.has(c.id));
  }, [activeProgram, selectedCourseIds]);

  const preview = useMemo(
    () => calculateAdmissionPreview(selectedCourses, Number(discountPercentage) || 0),
    [selectedCourses, discountPercentage]
  );

  const toggleCourse = (courseId: number) => {
    const current = new Set(selectedCourseIds.map(Number));
    if (current.has(courseId)) {
      current.delete(courseId);
    } else {
      current.add(courseId);
    }
    setValue('courseIds', Array.from(current), { shouldValidate: true });
  };

  const mutation = useMutation({
    mutationFn: studentsApi.createAdmission,
    onSuccess: (created) => {
      void queryClient.invalidateQueries({ queryKey: ['students'] });
      void queryClient.invalidateQueries({ queryKey: ['dashboard'] });
      void queryClient.invalidateQueries({ queryKey: ['dues'] });
      showSuccess('Admission saved', `${created.name} enrolled with payable ${formatBdt(created.totalPayable)}.`);
      navigate(`/students/${created.studentId}`);
    },
    onError: (err) => {
      showError('Admission failed', extractApiError(err).message);
    },
    onSettled: () => {
      submitLockRef.current = false;
    },
  });

  const onSubmit = (values: AdmissionFormValues) => {
    if (!selectedBranchId) {
      showError('Branch required', 'Please select or create a branch at the top before admitting a student.');
      return;
    }
    if (submitLockRef.current || mutation.isPending) return;
    submitLockRef.current = true;
    mutation.mutate({
      name: values.name.trim(),
      mobile: values.mobile.trim(),
      branchId: selectedBranchId,
      programId: Number(values.programId),
      courseIds: values.courseIds.map(Number),
      discountPercentage: Number(values.discountPercentage) || 0,
    });
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">Student Admission</h1>
        <p className="mt-1 text-sm text-slate-600">
          Admitting into branch:{' '}
          <span className="font-semibold text-indigo-700">
            {selectedBranch ? `[${selectedBranch.code}] ${selectedBranch.name}` : 'None selected'}
          </span>
        </p>
      </div>

      {!selectedBranch && (
        <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
          Please create or select an active branch in the top header before admitting students.
        </div>
      )}

      <div className="grid gap-6 lg:grid-cols-3">
        <form
          onSubmit={handleSubmit(onSubmit)}
          className="space-y-5 rounded-2xl border border-slate-200 bg-white p-6 shadow-xs lg:col-span-2"
        >
          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="student-name" className="block text-sm font-medium text-slate-700">
                Student Name <span className="text-rose-600">*</span>
              </label>
              <input
                id="student-name"
                type="text"
                placeholder="e.g., Tahmid Hasan"
                {...register('name')}
                className="mt-1.5 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
              />
              {errors.name && <p className="mt-1 text-xs text-rose-600">{errors.name.message}</p>}
            </div>

            <div>
              <label htmlFor="student-mobile" className="block text-sm font-medium text-slate-700">
                Mobile Number <span className="text-rose-600">*</span>
              </label>
              <input
                id="student-mobile"
                type="text"
                placeholder="e.g., 01712345678"
                {...register('mobile')}
                className="mt-1.5 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
              />
              {errors.mobile && <p className="mt-1 text-xs text-rose-600">{errors.mobile.message}</p>}
            </div>
          </div>

          <div>
            <label htmlFor="program-select" className="block text-sm font-medium text-slate-700">
              Training Program <span className="text-rose-600">*</span>
            </label>
            <select
              id="program-select"
              value={selectedProgramId}
              onChange={(e) => {
                setValue('programId', Number(e.target.value), { shouldValidate: true });
                setValue('courseIds', [], { shouldValidate: true });
              }}
              disabled={programsLoading || programs.length === 0}
              className="mt-1.5 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
            >
              {programs.length === 0 ? (
                <option value={0}>No programs available — create one in Setup</option>
              ) : (
                programs.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.name}
                  </option>
                ))
              )}
            </select>
            {errors.programId && <p className="mt-1 text-xs text-rose-600">{errors.programId.message}</p>}
          </div>

          <div>
            <div className="flex items-center justify-between">
              <label className="block text-sm font-medium text-slate-700">
                Select Courses <span className="text-rose-600">*</span>
              </label>
              {activeProgram && activeProgram.courses.length > 0 && (
                <button
                  type="button"
                  onClick={() =>
                    setValue(
                      'courseIds',
                      activeProgram.courses.map((c) => c.id),
                      { shouldValidate: true }
                    )
                  }
                  className="text-xs font-semibold text-indigo-600 hover:underline"
                >
                  Select All
                </button>
              )}
            </div>

            {!activeProgram || activeProgram.courses.length === 0 ? (
              <p className="mt-2 text-xs text-slate-500">No courses found under this program.</p>
            ) : (
              <div className="mt-2 space-y-2">
                {activeProgram.courses.map((course) => {
                  const checked = selectedCourseIds.includes(course.id);
                  return (
                    <label
                      key={course.id}
                      className={`flex cursor-pointer items-center justify-between rounded-xl border px-4 py-3 text-sm transition ${
                        checked
                          ? 'border-indigo-500 bg-indigo-50/50'
                          : 'border-slate-200 bg-white hover:border-slate-300'
                      }`}
                    >
                      <div className="flex items-center gap-3">
                        <input
                          type="checkbox"
                          checked={checked}
                          onChange={() => toggleCourse(course.id)}
                          className="h-4 w-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
                        />
                        <span className="font-medium text-slate-900">{course.name}</span>
                      </div>
                      <span className="font-semibold text-slate-700">{formatBdt(course.currentFee)}</span>
                    </label>
                  );
                })}
              </div>
            )}
            {errors.courseIds && <p className="mt-1 text-xs text-rose-600">{errors.courseIds.message}</p>}
          </div>

          <div className="max-w-xs">
            <label htmlFor="discount-pct" className="block text-sm font-medium text-slate-700">
              Admission Discount (%)
            </label>
            <input
              id="discount-pct"
              type="number"
              min={0}
              max={100}
              step="0.01"
              {...register('discountPercentage', { valueAsNumber: true })}
              className="mt-1.5 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
            />
            <p className="mt-1 text-xs text-slate-500">0 to 100%, up to 2 decimal places.</p>
            {errors.discountPercentage && (
              <p className="mt-1 text-xs text-rose-600">{errors.discountPercentage.message}</p>
            )}
          </div>

          <div className="pt-2">
            <button
              type="submit"
              disabled={!selectedBranchId || mutation.isPending}
              className="inline-flex items-center gap-2 rounded-xl bg-indigo-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 disabled:cursor-not-allowed disabled:opacity-50"
            >
              <UserPlus className="h-4 w-4" />
              {mutation.isPending ? 'Saving Admission...' : 'Save Student Admission'}
            </button>
          </div>
        </form>

        {/* Live Fee Breakdown */}
        <aside className="h-fit rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
          <div className="flex items-center gap-2 text-slate-900">
            <Calculator className="h-5 w-5 text-indigo-600" />
            <h2 className="text-lg font-semibold">Live Fee Breakdown</h2>
          </div>

          <div className="mt-4 space-y-2.5 text-sm">
            {selectedCourses.length === 0 ? (
              <p className="text-xs text-slate-500">Select one or more courses to preview fee totals.</p>
            ) : (
              selectedCourses.map((c) => (
                <div key={c.id} className="flex justify-between text-slate-700">
                  <span className="truncate pr-2">{c.name}</span>
                  <span className="shrink-0 font-medium">{formatBdt(c.currentFee)}</span>
                </div>
              ))
            )}
          </div>

          <div className="mt-5 space-y-2.5 border-t border-slate-200 pt-4 text-sm">
            <div className="flex justify-between">
              <span className="text-slate-600">Total Course Fee</span>
              <span className="font-semibold text-slate-900">{formatBdt(preview.totalFee)}</span>
            </div>
            <div className="flex justify-between">
              <span className="text-slate-600">Discount ({preview.discountPercentage}%)</span>
              <span className="font-semibold text-emerald-700">- {formatBdt(preview.totalDiscount)}</span>
            </div>
            <div className="flex justify-between border-t border-slate-200 pt-3 text-base">
              <span className="font-bold text-slate-900">Total Payable</span>
              <span className="font-bold text-indigo-700">{formatBdt(preview.totalPayable)}</span>
            </div>
          </div>

          <p className="mt-4 rounded-lg bg-slate-50 p-3 text-xs text-slate-500">
            Once saved, these course fees and discount amounts are permanently locked as immutable historical admission data.
          </p>
        </aside>
      </div>
    </div>
  );
}
