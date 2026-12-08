import { createContext, useContext, useEffect, useState, type ReactNode } from 'react';
import { useQuery } from '@tanstack/react-query';
import { branchesApi } from '../api/endpoints';
import type { BranchDto } from '../types/api';

interface BranchContextValue {
  branches: BranchDto[];
  selectedBranch: BranchDto | null;
  selectedBranchId: number | null;
  setSelectedBranchId: (id: number) => void;
  isLoading: boolean;
  isError: boolean;
  error: unknown;
  refetchBranches: () => void;
}

const STORAGE_KEY = 'ti_selected_branch_id';

const BranchContext = createContext<BranchContextValue | undefined>(undefined);

export function BranchProvider({ children }: { children: ReactNode }) {
  const [selectedBranchId, setSelectedBranchIdState] = useState<number | null>(() => {
    const saved = localStorage.getItem(STORAGE_KEY);
    if (!saved) return null;
    const parsed = Number(saved);
    return Number.isInteger(parsed) && parsed > 0 ? parsed : null;
  });

  const { data: branches = [], isLoading, isError, error, refetch } = useQuery({
    queryKey: ['branches'],
    queryFn: branchesApi.getAll,
    staleTime: 60_000,
  });

  useEffect(() => {
    if (branches.length === 0) return;

    const exists = selectedBranchId !== null && branches.some((b) => b.id === selectedBranchId);
    if (!exists) {
      const firstId = branches[0].id;
      setSelectedBranchIdState(firstId);
      localStorage.setItem(STORAGE_KEY, String(firstId));
    }
  }, [branches, selectedBranchId]);

  const setSelectedBranchId = (id: number) => {
    setSelectedBranchIdState(id);
    localStorage.setItem(STORAGE_KEY, String(id));
  };

  const selectedBranch = branches.find((b) => b.id === selectedBranchId) ?? null;

  return (
    <BranchContext.Provider
      value={{
        branches,
        selectedBranch,
        selectedBranchId: selectedBranch?.id ?? null,
        setSelectedBranchId,
        isLoading,
        isError,
        error,
        refetchBranches: () => void refetch(),
      }}
    >
      {children}
    </BranchContext.Provider>
  );
}

export function useBranchContext(): BranchContextValue {
  const ctx = useContext(BranchContext);
  if (!ctx) {
    throw new Error('useBranchContext must be used inside BranchProvider');
  }
  return ctx;
}
