import { useState, type ReactNode } from 'react';
import { NavLink } from 'react-router-dom';
import {
  Building2,
  ClipboardList,
  FileBarChart2,
  GraduationCap,
  LayoutDashboard,
  Menu,
  Settings,
  UserPlus,
  Users,
  X,
} from 'lucide-react';
import { useBranchContext } from '../context/BranchContext';
import { extractApiError } from '../api/client';

const navItems = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard, end: true },
  { to: '/admissions/new', label: 'Student Admission', icon: UserPlus },
  { to: '/students', label: 'Students & Payments', icon: Users },
  { to: '/reports/collections', label: 'Daily Collection Report', icon: FileBarChart2 },
  { to: '/reports/dues', label: 'Branch Due Report', icon: ClipboardList },
  { to: '/setup', label: 'Branches & Programs Setup', icon: Settings },
];

export function AppShell({ children }: { children: ReactNode }) {
  const [mobileNavOpen, setMobileNavOpen] = useState(false);
  const { branches, selectedBranch, selectedBranchId, setSelectedBranchId, isLoading, isError, error } =
    useBranchContext();

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      {/* Top Global Header with Branch Dropdown */}
      <header className="sticky top-0 z-30 border-b border-slate-200 bg-white shadow-xs print:hidden">
        <div className="mx-auto flex max-w-7xl items-center justify-between gap-4 px-4 py-3 sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => setMobileNavOpen((v) => !v)}
              className="rounded-lg p-2 text-slate-600 hover:bg-slate-100 lg:hidden"
              aria-label="Toggle navigation"
            >
              {mobileNavOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
            </button>
            <div className="flex items-center gap-2.5">
              <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-indigo-600 text-white">
                <GraduationCap className="h-5 w-5" />
              </div>
              <div>
                <span className="block text-sm font-bold tracking-tight text-slate-900 sm:text-base">
                  OnnoRokom Training Institute
                </span>
                <span className="hidden text-xs text-slate-500 sm:block">
                  
                </span>
              </div>
            </div>
          </div>

          <div className="flex items-center gap-3">
            <div className="flex items-center gap-2 rounded-xl border border-slate-200 bg-slate-50 px-3 py-1.5">
              <Building2 className="h-4 w-4 shrink-0 text-indigo-600" />
              <label htmlFor="global-branch-select" className="hidden text-xs font-medium text-slate-500 sm:inline">
                Active Branch:
              </label>
              {isLoading ? (
                <span className="text-xs text-slate-500">Loading branches...</span>
              ) : branches.length === 0 ? (
                <NavLink
                  to="/setup"
                  className="text-xs font-semibold text-indigo-600 hover:underline"
                >
                  + Create First Branch
                </NavLink>
              ) : (
                <select
                  id="global-branch-select"
                  value={selectedBranchId ?? ''}
                  onChange={(e) => setSelectedBranchId(Number(e.target.value))}
                  className="bg-transparent text-sm font-semibold text-slate-900 focus:outline-none"
                >
                  {branches.map((b) => (
                    <option key={b.id} value={b.id}>
                      [{b.code}] {b.name}
                    </option>
                  ))}
                </select>
              )}
            </div>
            {selectedBranch && (
              <span className="hidden rounded-full bg-indigo-50 px-2.5 py-1 text-xs font-medium text-indigo-700 md:inline-block">
                Counter: {selectedBranch.name}
              </span>
            )}
          </div>
        </div>
      </header>

      <div className="mx-auto flex max-w-7xl gap-6 px-4 py-6 sm:px-6">
        {/* Sidebar Navigation */}
        <aside
          className={`${
            mobileNavOpen ? 'fixed inset-y-0 left-0 z-40 block w-64 bg-white p-4 shadow-xl lg:static' : 'hidden'
          } w-64 shrink-0 lg:block print:hidden`}
        >
          <nav className="sticky top-22 space-y-1">
            {navItems.map((item) => {
              const Icon = item.icon;
              return (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.end}
                  onClick={() => setMobileNavOpen(false)}
                  className={({ isActive }) =>
                    `flex items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-medium transition ${
                      isActive
                        ? 'bg-indigo-600 text-white shadow-xs'
                        : 'text-slate-700 hover:bg-white hover:text-slate-900'
                    }`
                  }
                >
                  <Icon className="h-4 w-4 shrink-0" />
                  <span>{item.label}</span>
                </NavLink>
              );
            })}
          </nav>
        </aside>

        {/* Main Page Content */}
        <main className="min-w-0 flex-1">
          {isError && (
            <div className="mb-4 rounded-xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
              <strong>Backend connection issue:</strong> {extractApiError(error).message}
            </div>
          )}
          {children}
        </main>
      </div>
    </div>
  );
}
