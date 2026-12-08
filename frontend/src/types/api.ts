export interface BranchDto {
  id: number;
  code: string;
  name: string;
  address: string | null;
  createdAt: string;
}

export interface CreateBranchRequest {
  name: string;
  address?: string;
}

export interface CourseDto {
  id: number;
  programId: number;
  name: string;
  currentFee: number;
  createdAt: string;
  updatedAt: string;
}

export interface ProgramDto {
  id: number;
  name: string;
  description: string | null;
  createdAt: string;
  courses: CourseDto[];
}

export interface CourseInputItem {
  name: string;
  currentFee: number;
}

export interface CreateProgramRequest {
  name: string;
  description?: string;
  courses: CourseInputItem[];
}

export interface CreateStudentAdmissionRequest {
  name: string;
  mobile: string;
  branchId: number;
  programId: number;
  courseIds: number[];
  discountPercentage: number;
}

export interface StudentListItemDto {
  studentId: number;
  admissionId: number;
  name: string;
  mobile: string;
  branchId: number;
  branchName: string;
  programId: number;
  programName: string;
  totalPayable: number;
  totalPaid: number;
  due: number;
  admittedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AdmissionCourseDetailDto {
  courseId: number;
  courseName: string;
  originalFee: number;
  allocatedDiscount: number;
  netPayable: number;
}

export interface ReversalItemDto {
  id: number;
  paymentId: number;
  originalReceiptNumber: string;
  originalBranchId: number;
  originalBranchName: string;
  amount: number;
  reason: string;
  reversedAt: string;
}

export interface PaymentItemDto {
  id: number;
  branchId: number;
  branchName: string;
  receiptNumber: string;
  amount: number;
  note: string | null;
  receivedAt: string;
  isReversed: boolean;
  reversal: ReversalItemDto | null;
}

export interface StudentDetailDto {
  studentId: number;
  admissionId: number;
  name: string;
  mobile: string;
  branchId: number;
  branchName: string;
  programId: number;
  programName: string;
  admittedAt: string;
  totalCourseFee: number;
  discountPercentage: number;
  discountAmount: number;
  totalPayable: number;
  totalReceived: number;
  totalReversed: number;
  netPaid: number;
  outstandingDue: number;
  courses: AdmissionCourseDetailDto[];
  payments: PaymentItemDto[];
  reversals: ReversalItemDto[];
}

export interface PaymentReceiptDto {
  paymentId: number;
  studentId: number;
  studentName: string;
  studentMobile: string;
  admissionId: number;
  branchId: number;
  branchCode: string;
  branchName: string;
  programName: string;
  receiptNumber: string;
  amount: number;
  note: string | null;
  receivedAt: string;
  totalPayable: number;
  totalPaidAfterPayment: number;
  remainingDue: number;
}

export interface PaymentReversalResponseDto {
  reversalId: number;
  paymentId: number;
  studentId: number;
  originalReceiptNumber: string;
  originalBranchId: number;
  originalBranchName: string;
  amount: number;
  reason: string;
  reversedAt: string;
  updatedOutstandingDue: number;
}

export interface CollectionPaymentRowDto {
  paymentId: number;
  studentId: number;
  studentName: string;
  studentMobile: string;
  receiptNumber: string;
  amount: number;
  note: string | null;
  receivedAt: string;
  isReversed: boolean;
}

export interface CollectionReversalRowDto {
  reversalId: number;
  paymentId: number;
  studentId: number;
  studentName: string;
  originalReceiptNumber: string;
  amount: number;
  reason: string;
  reversedAt: string;
}

export interface DailyCollectionReportDto {
  branchId: number;
  branchName: string;
  branchCode: string;
  date: string;
  totalCollected: number;
  paymentCount: number;
  totalReversed: number;
  reversalCount: number;
  netCollection: number;
  payments: CollectionPaymentRowDto[];
  reversals: CollectionReversalRowDto[];
}

export interface StudentDueRowDto {
  studentId: number;
  studentName: string;
  mobile: string;
  totalPayable: number;
  totalReceived: number;
  totalReversed: number;
  due: number;
}

export interface ProgramDueGroupDto {
  programId: number;
  programName: string;
  studentCount: number;
  totalPayable: number;
  totalReceived: number;
  totalReversed: number;
  totalDue: number;
  students: StudentDueRowDto[];
}

export interface BranchDueReportDto {
  branchId: number;
  branchName: string;
  branchCode: string;
  totalDue: number;
  totalStudentsWithDue: number;
  programs: ProgramDueGroupDto[];
}

export interface DashboardSummaryDto {
  branchId: number;
  branchName: string;
  branchCode: string;
  date: string;
  totalStudents: number;
  totalOutstandingDues: number;
  todaysCollection: number;
  todaysPaymentCount: number;
  todaysReversalAmount: number;
  todaysReversalCount: number;
  todaysNetCollection: number;
}
