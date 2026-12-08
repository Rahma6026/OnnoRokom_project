import { apiClient } from './client';
import type {
  BranchDto,
  BranchDueReportDto,
  CourseDto,
  CourseInputItem,
  CreateBranchRequest,
  CreateProgramRequest,
  CreateStudentAdmissionRequest,
  DailyCollectionReportDto,
  DashboardSummaryDto,
  PagedResult,
  PaymentReceiptDto,
  PaymentReversalResponseDto,
  ProgramDto,
  StudentDetailDto,
  StudentListItemDto,
} from '../types/api';

export const branchesApi = {
  getAll: async (): Promise<BranchDto[]> => {
    const { data } = await apiClient.get<BranchDto[]>('/branches');
    return data;
  },
  create: async (payload: CreateBranchRequest): Promise<BranchDto> => {
    const { data } = await apiClient.post<BranchDto>('/branches', payload);
    return data;
  },
  getDashboard: async (branchId: number, date?: string): Promise<DashboardSummaryDto> => {
    const { data } = await apiClient.get<DashboardSummaryDto>(`/branches/${branchId}/dashboard`, {
      params: date ? { date } : undefined,
    });
    return data;
  },
  getDailyCollections: async (branchId: number, date: string): Promise<DailyCollectionReportDto> => {
    const { data } = await apiClient.get<DailyCollectionReportDto>(`/branches/${branchId}/collections`, {
      params: { date },
    });
    return data;
  },
  getBranchDues: async (branchId: number, programId?: number): Promise<BranchDueReportDto> => {
    const { data } = await apiClient.get<BranchDueReportDto>(`/branches/${branchId}/dues`, {
      params: programId ? { programId } : undefined,
    });
    return data;
  },
};

export const programsApi = {
  getAll: async (): Promise<ProgramDto[]> => {
    const { data } = await apiClient.get<ProgramDto[]>('/programs');
    return data;
  },
  create: async (payload: CreateProgramRequest): Promise<ProgramDto> => {
    const { data } = await apiClient.post<ProgramDto>('/programs', payload);
    return data;
  },
  addCourses: async (programId: number, courses: CourseInputItem[]): Promise<ProgramDto> => {
    const { data } = await apiClient.post<ProgramDto>(`/programs/${programId}/courses`, { courses });
    return data;
  },
  updateCourseFee: async (courseId: number, currentFee: number): Promise<CourseDto> => {
    const { data } = await apiClient.patch<CourseDto>(`/courses/${courseId}`, { currentFee });
    return data;
  },
};

export const studentsApi = {
  createAdmission: async (payload: CreateStudentAdmissionRequest): Promise<StudentDetailDto> => {
    const { data } = await apiClient.post<StudentDetailDto>('/students', payload);
    return data;
  },
  list: async (params: {
    search?: string;
    branchId?: number;
    page?: number;
    pageSize?: number;
  }): Promise<PagedResult<StudentListItemDto>> => {
    const { data } = await apiClient.get<PagedResult<StudentListItemDto>>('/students', { params });
    return data;
  },
  getDetails: async (studentId: number): Promise<StudentDetailDto> => {
    const { data } = await apiClient.get<StudentDetailDto>(`/students/${studentId}`);
    return data;
  },
  collectPayment: async (
    studentId: number,
    payload: { branchId: number; amount: number; note?: string },
    idempotencyKey: string
  ): Promise<PaymentReceiptDto> => {
    const { data } = await apiClient.post<PaymentReceiptDto>(
      `/students/${studentId}/payments`,
      payload,
      { headers: { 'Idempotency-Key': idempotencyKey } }
    );
    return data;
  },
};

export const paymentsApi = {
  reverse: async (
    paymentId: number,
    reason: string,
    idempotencyKey: string
  ): Promise<PaymentReversalResponseDto> => {
    const { data } = await apiClient.post<PaymentReversalResponseDto>(
      `/payments/${paymentId}/reversal`,
      { reason },
      { headers: { 'Idempotency-Key': idempotencyKey } }
    );
    return data;
  },
};
