import { useState } from 'react';
import { useFieldArray, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Building2, Layers, Plus, Trash2, Check } from 'lucide-react';
import { branchesApi, programsApi } from '../api/endpoints';
import { extractApiError } from '../api/client';
import { useBranchContext } from '../context/BranchContext';
import { useToast } from '../context/ToastContext';
import { createBranchSchema, createProgramSchema } from '../schemas/validation';
import type { CourseDto, ProgramDto } from '../types/api';
import { formatBdt } from '../utils/format';

interface BranchFormValues {
  name: string;
  address?: string;
}

interface ProgramFormValues {
  name: string;
  description?: string;
  courses: Array<{ name: string; currentFee: number }>;
}

function CourseFeeEditor({ course }: { course: CourseDto }) {
  const [editing, setEditing] = useState(false);
  const [feeInput, setFeeInput] = useState(String(course.currentFee));
  const queryClient = useQueryClient();
  const { showSuccess, showError } = useToast();

  const mutation = useMutation({
    mutationFn: (newFee: number) => programsApi.updateCourseFee(course.id, newFee),
    onSuccess: (updated) => {
      void queryClient.invalidateQueries({ queryKey: ['programs'] });
      setEditing(false);
      showSuccess('Course fee updated', `${updated.name} is now ${formatBdt(updated.currentFee)} for future admissions.`);
    },
    onError: (err) => {
      showError('Failed to update course fee', extractApiError(err).message);
    },
  });

  const handleSave = () => {
    const parsed = Number(feeInput);
    if (!Number.isInteger(parsed) || parsed < 0) {
      showError('Invalid fee', 'Fee must be a non-negative integer BDT amount.');
      return;
    }
    mutation.mutate(parsed);
  };

  return (
    <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-slate-200 bg-slate-50 px-3.5 py-2.5 text-sm">
      <div>
        <span className="font-medium text-slate-900">{course.name}</span>
      </div>
      <div className="flex items-center gap-2">
        {editing ? (
          <>
            <input
              type="number"
              min={0}
              step={1}
              value={feeInput}
              onChange={(e) => setFeeInput(e.target.value)}
              className="w-28 rounded-md border border-slate-300 bg-white px-2.5 py-1 text-right text-sm focus:border-indigo-500 focus:outline-none"
            />
            <button
              type="button"
              onClick={handleSave}
              disabled={mutation.isPending}
              className="inline-flex items-center gap-1 rounded-md bg-emerald-600 px-2.5 py-1 text-xs font-medium text-white hover:bg-emerald-700 disabled:opacity-50"
            >
              <Check className="h-3.5 w-3.5" />
              Save
            </button>
            <button
              type="button"
              onClick={() => {
                setFeeInput(String(course.currentFee));
                setEditing(false);
              }}
              className="rounded-md border border-slate-300 bg-white px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-100"
            >
              Cancel
            </button>
          </>
        ) : (
          <>
            <span className="font-semibold text-slate-800">{formatBdt(course.currentFee)}</span>
            <button
              type="button"
              onClick={() => {
                setFeeInput(String(course.currentFee));
                setEditing(true);
              }}
              className="rounded-md border border-slate-300 bg-white px-2.5 py-1 text-xs font-medium text-indigo-700 hover:bg-indigo-50"
            >
              Update Fee
            </button>
          </>
        )}
      </div>
    </div>
  );
}

function AddCourseInlineForm({ program }: { program: ProgramDto }) {
  const [open, setOpen] = useState(false);
  const [name, setName] = useState('');
  const [fee, setFee] = useState('');
  const queryClient = useQueryClient();
  const { showSuccess, showError } = useToast();

  const mutation = useMutation({
    mutationFn: () => programsApi.addCourses(program.id, [{ name: name.trim(), currentFee: Number(fee) }]),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['programs'] });
      setName('');
      setFee('');
      setOpen(false);
      showSuccess('Course added', `Added course to ${program.name}.`);
    },
    onError: (err) => {
      showError('Could not add course', extractApiError(err).message);
    },
  });

  if (!open) {
    return (
      <button
        type="button"
        onClick={() => setOpen(true)}
        className="mt-2 inline-flex items-center gap-1 text-xs font-semibold text-indigo-600 hover:text-indigo-800"
      >
        <Plus className="h-3.5 w-3.5" />
        Add Course to {program.name}
      </button>
    );
  }

  return (
    <div className="mt-3 flex flex-wrap items-end gap-2 rounded-lg border border-indigo-200 bg-indigo-50/40 p-3">
      <div className="min-w-[180px] flex-1">
        <label className="block text-xs font-medium text-slate-700">Course Name</label>
        <input
          type="text"
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder="e.g., System Design"
          className="mt-1 w-full rounded-md border border-slate-300 bg-white px-2.5 py-1.5 text-sm"
        />
      </div>
      <div className="w-36">
        <label className="block text-xs font-medium text-slate-700">Fee (BDT)</label>
        <input
          type="number"
          min={0}
          step={1}
          value={fee}
          onChange={(e) => setFee(e.target.value)}
          placeholder="5000"
          className="mt-1 w-full rounded-md border border-slate-300 bg-white px-2.5 py-1.5 text-sm"
        />
      </div>
      <button
        type="button"
        disabled={mutation.isPending || !name.trim() || fee === '' || !Number.isInteger(Number(fee)) || Number(fee) < 0}
        onClick={() => mutation.mutate()}
        className="rounded-md bg-indigo-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-indigo-700 disabled:opacity-50"
      >
        {mutation.isPending ? 'Adding...' : 'Add'}
      </button>
      <button
        type="button"
        onClick={() => setOpen(false)}
        className="rounded-md border border-slate-300 bg-white px-3 py-1.5 text-xs font-medium text-slate-700"
      >
        Cancel
      </button>
    </div>
  );
}

export function SetupPage() {
  const queryClient = useQueryClient();
  const { branches, setSelectedBranchId } = useBranchContext();
  const { showSuccess, showError } = useToast();

  const { data: programs = [], isLoading: programsLoading, isError: programsError, error: programsErr } = useQuery({
    queryKey: ['programs'],
    queryFn: programsApi.getAll,
  });

  const branchForm = useForm<BranchFormValues>({
    resolver: zodResolver(createBranchSchema),
    defaultValues: { name: '', address: '' },
  });

  const createBranchMutation = useMutation({
    mutationFn: branchesApi.create,
    onSuccess: (created) => {
      void queryClient.invalidateQueries({ queryKey: ['branches'] });
      setSelectedBranchId(created.id);
      branchForm.reset({ name: '', address: '' });
      showSuccess('Branch created', `[${created.code}] ${created.name} is ready and selected.`);
    },
    onError: (err) => {
      showError('Failed to create branch', extractApiError(err).message);
    },
  });

  const programForm = useForm<ProgramFormValues>({
    resolver: zodResolver(createProgramSchema),
    defaultValues: {
      name: '',
      description: '',
      courses: [{ name: '', currentFee: 0 }],
    },
  });

  const { fields, append, remove } = useFieldArray({
    control: programForm.control,
    name: 'courses',
  });

  const createProgramMutation = useMutation({
    mutationFn: programsApi.create,
    onSuccess: (created) => {
      void queryClient.invalidateQueries({ queryKey: ['programs'] });
      programForm.reset({ name: '', description: '', courses: [{ name: '', currentFee: 0 }] });
      showSuccess('Program created', `${created.name} with ${created.courses.length} course(s).`);
    },
    onError: (err) => {
      showError('Failed to create program', extractApiError(err).message);
    },
  });

  return (
    <div className="space-y-8">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">Branches &amp; Programs Setup</h1>
        <p className="mt-1 text-sm text-slate-600">
          Configure branches, training programs, courses, and current course fees. Updating a fee applies only to future admissions.
        </p>
      </div>

      <div className="grid gap-6 lg:grid-cols-2">
        {/* Branch Creation + List */}
        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
          <div className="flex items-center gap-2">
            <Building2 className="h-5 w-5 text-indigo-600" />
            <h2 className="text-lg font-semibold text-slate-900">Create Branch</h2>
          </div>

          <form
            onSubmit={branchForm.handleSubmit((vals) => createBranchMutation.mutate(vals))}
            className="mt-4 space-y-4"
          >
            <div>
              <label htmlFor="branch-name" className="block text-sm font-medium text-slate-700">
                Branch Name <span className="text-rose-600">*</span>
              </label>
              <input
                id="branch-name"
                type="text"
                placeholder="e.g., Dhaka Branch"
                {...branchForm.register('name')}
                className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
              />
              {branchForm.formState.errors.name && (
                <p className="mt-1 text-xs text-rose-600">{branchForm.formState.errors.name.message}</p>
              )}
            </div>

            <div>
              <label htmlFor="branch-address" className="block text-sm font-medium text-slate-700">
                Address (Optional)
              </label>
              <input
                id="branch-address"
                type="text"
                placeholder="e.g., Kawran Bazar, Dhaka"
                {...branchForm.register('address')}
                className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
              />
            </div>

            <button
              type="submit"
              disabled={createBranchMutation.isPending}
              className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:opacity-50"
            >
              {createBranchMutation.isPending ? 'Creating...' : 'Create Branch'}
            </button>
          </form>

          <div className="mt-6 border-t border-slate-200 pt-4">
            <h3 className="text-sm font-semibold text-slate-700">Existing Branches ({branches.length})</h3>
            {branches.length === 0 ? (
              <p className="mt-2 text-xs text-slate-500">No branches created yet.</p>
            ) : (
              <ul className="mt-3 space-y-2">
                {branches.map((b) => (
                  <li
                    key={b.id}
                    className="flex items-center justify-between rounded-lg border border-slate-200 bg-slate-50 px-3.5 py-2 text-sm"
                  >
                    <div>
                      <span className="font-mono text-xs font-bold text-indigo-700">[{b.code}]</span>{' '}
                      <span className="font-medium text-slate-900">{b.name}</span>
                      {b.address && <span className="ml-2 text-xs text-slate-500">• {b.address}</span>}
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </section>

        {/* Create Program with Courses */}
        <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
          <div className="flex items-center gap-2">
            <Layers className="h-5 w-5 text-indigo-600" />
            <h2 className="text-lg font-semibold text-slate-900">Create Training Program</h2>
          </div>

          <form
            onSubmit={programForm.handleSubmit((vals) => createProgramMutation.mutate(vals))}
            className="mt-4 space-y-4"
          >
            <div>
              <label htmlFor="program-name" className="block text-sm font-medium text-slate-700">
                Program Name <span className="text-rose-600">*</span>
              </label>
              <input
                id="program-name"
                type="text"
                placeholder="e.g., Web Development - Spring 2027 Batch"
                {...programForm.register('name')}
                className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
              />
              {programForm.formState.errors.name && (
                <p className="mt-1 text-xs text-rose-600">{programForm.formState.errors.name.message}</p>
              )}
            </div>

            <div>
              <label htmlFor="program-desc" className="block text-sm font-medium text-slate-700">
                Description (Optional)
              </label>
              <input
                id="program-desc"
                type="text"
                placeholder="Batch overview"
                {...programForm.register('description')}
                className="mt-1 w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200 focus:outline-none"
              />
            </div>

            <div className="space-y-2.5">
              <div className="flex items-center justify-between">
                <label className="text-sm font-medium text-slate-700">Courses &amp; Fees (BDT)</label>
                <button
                  type="button"
                  onClick={() => append({ name: '', currentFee: 0 })}
                  className="inline-flex items-center gap-1 text-xs font-semibold text-indigo-600 hover:text-indigo-800"
                >
                  <Plus className="h-3.5 w-3.5" />
                  Add Course Row
                </button>
              </div>

              {fields.map((field, idx) => (
                <div key={field.id} className="flex items-start gap-2">
                  <div className="flex-1">
                    <input
                      type="text"
                      placeholder="Course name"
                      {...programForm.register(`courses.${idx}.name`)}
                      className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    />
                    {programForm.formState.errors.courses?.[idx]?.name && (
                      <p className="mt-0.5 text-xs text-rose-600">
                        {programForm.formState.errors.courses[idx]?.name?.message}
                      </p>
                    )}
                  </div>
                  <div className="w-32">
                    <input
                      type="number"
                      min={0}
                      step={1}
                      placeholder="Fee (BDT)"
                      {...programForm.register(`courses.${idx}.currentFee`, { valueAsNumber: true })}
                      className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm"
                    />
                    {programForm.formState.errors.courses?.[idx]?.currentFee && (
                      <p className="mt-0.5 text-xs text-rose-600">
                        {programForm.formState.errors.courses[idx]?.currentFee?.message}
                      </p>
                    )}
                  </div>
                  {fields.length > 1 && (
                    <button
                      type="button"
                      onClick={() => remove(idx)}
                      className="rounded-lg p-2 text-rose-600 hover:bg-rose-50"
                      aria-label="Remove course row"
                    >
                      <Trash2 className="h-4 w-4" />
                    </button>
                  )}
                </div>
              ))}
            </div>

            <button
              type="submit"
              disabled={createProgramMutation.isPending}
              className="rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-700 disabled:opacity-50"
            >
              {createProgramMutation.isPending ? 'Creating Program...' : 'Create Program'}
            </button>
          </form>
        </section>
      </div>

      {/* Existing Programs & Course Fee Management */}
      <section className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs">
        <h2 className="text-lg font-semibold text-slate-900">Programs &amp; Current Course Fees</h2>
        <p className="mt-1 text-xs text-slate-500">
          Historical fee protection: editing a course fee updates future admissions only; existing student dues remain untouched.
        </p>

        {programsError && (
          <div className="mt-4 rounded-lg border border-rose-200 bg-rose-50 p-3 text-sm text-rose-800">
            {extractApiError(programsErr).message}
          </div>
        )}

        {programsLoading ? (
          <p className="mt-4 text-sm text-slate-500">Loading programs...</p>
        ) : programs.length === 0 ? (
          <p className="mt-4 text-sm text-slate-500">No training programs created yet.</p>
        ) : (
          <div className="mt-4 space-y-4">
            {programs.map((program) => (
              <div key={program.id} className="rounded-xl border border-slate-200 p-4">
                <div className="flex flex-wrap items-baseline justify-between gap-2">
                  <div>
                    <h3 className="text-base font-semibold text-slate-900">{program.name}</h3>
                    {program.description && <p className="text-xs text-slate-500">{program.description}</p>}
                  </div>
                  <span className="text-xs font-medium text-slate-500">
                    {program.courses.length} course(s) • Full Bundle:{' '}
                    {formatBdt(program.courses.reduce((s, c) => s + c.currentFee, 0))}
                  </span>
                </div>

                <div className="mt-3 space-y-2">
                  {program.courses.map((course) => (
                    <CourseFeeEditor key={course.id} course={course} />
                  ))}
                </div>

                <AddCourseInlineForm program={program} />
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
