import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { ErrorBoundary } from './components/ErrorBoundary';
import { BranchProvider } from './context/BranchContext';
import { ToastProvider } from './context/ToastContext';
import { AppShell } from './layouts/AppShell';
import { AdmissionPage } from './pages/AdmissionPage';
import { BranchDueReportPage } from './pages/BranchDueReportPage';
import { DailyCollectionReportPage } from './pages/DailyCollectionReportPage';
import { DashboardPage } from './pages/DashboardPage';
import { SetupPage } from './pages/SetupPage';
import { StudentDetailsPage } from './pages/StudentDetailsPage';
import { StudentListPage } from './pages/StudentListPage';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

export function App() {
  return (
    <ErrorBoundary>
      <QueryClientProvider client={queryClient}>
        <ToastProvider>
          <BranchProvider>
            <BrowserRouter>
              <AppShell>
                <Routes>
                  <Route path="/" element={<DashboardPage />} />
                  <Route path="/setup" element={<SetupPage />} />
                  <Route path="/admissions/new" element={<AdmissionPage />} />
                  <Route path="/students" element={<StudentListPage />} />
                  <Route path="/students/:studentId" element={<StudentDetailsPage />} />
                  <Route path="/reports/collections" element={<DailyCollectionReportPage />} />
                  <Route path="/reports/dues" element={<BranchDueReportPage />} />
                  <Route path="*" element={<Navigate to="/" replace />} />
                </Routes>
              </AppShell>
            </BrowserRouter>
          </BranchProvider>
        </ToastProvider>
      </QueryClientProvider>
    </ErrorBoundary>
  );
}

export default App;
