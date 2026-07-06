// ── ENUMS ──────────────────────────────────────────────────────────────────

export enum EmployeeStatus {
  Active = 'Active',
  Inactive = 'Inactive',
  OnLeave = 'OnLeave',
  Resigned = 'Resigned',
  Terminated = 'Terminated',
  Probation = 'Probation',
  NoticeP = 'NoticeP',
  Candidate = 'Candidate',
}

export enum EmploymentType {
  FullTime = 'FullTime',
  PartTime = 'PartTime',
  Contract = 'Contract',
  Intern = 'Intern',
  Consultant = 'Consultant',
}

export enum Gender {
  Male = 'Male',
  Female = 'Female',
  Other = 'Other',
  PreferNotToSay = 'PreferNotToSay',
}

export enum MaritalStatus {
  Married = 'Married',
  Separated = 'Seprated',
  Divorced = 'Divorced',
  Single = 'Single',
}

export enum BloodGroup {
  OPositive = 'OPositive',
  ONegative = 'ONegative',
  APositive = 'APositive',
  ANegative = 'ANegative',
  BPositive = 'BPositive',
  BNegative = 'BNegative',
  ABPositive = 'ABPositive',
  ABNegative = 'ABNegative',
  Unknown = 'Unknown',
}

export enum LeaveStatus {
  Pending = 'Pending',
  Approved = 'Approved',
  Rejected = 'Rejected',
  Cancelled = 'Cancelled',
}

export enum LeaveType {
  CasualLeave = 'CasualLeave',
  SickLeave = 'SickLeave',
  EarnedLeave = 'EarnedLeave',
  MaternityLeave = 'MaternityLeave',
  PaternityLeave = 'PaternityLeave',
  CompOffLeave = 'CompOffLeave',
  UnpaidLeave = 'UnpaidLeave',
  BereavementLeave = 'BereavementLeave',
}

export enum PayrollStatus {
  Draft = 'Draft',
  Processing = 'Processing',
  Processed = 'Processed',
  Paid = 'Paid',
  OnHold = 'OnHold',
}

export enum AppraisalStatus {
  Draft = 'Draft',
  InProgress = 'InProgress',
  Submitted = 'Submitted',
  Reviewed = 'Reviewed',
  Closed = 'Closed',
}

export enum GoalStatus {
  NotStarted = 'NotStarted',
  InProgress = 'InProgress',
  Completed = 'Completed',
  Cancelled = 'Cancelled',
}

export enum Rating {
  Poor = 1,
  BelowAverage = 2,
  Average = 3,
  Good = 4,
  Excellent = 5,
}

export enum ApplicationStatus {
  Applied = 'Applied',
  Shortlisted = 'Shortlisted',
  InterviewScheduled = 'InterviewScheduled',
  InterviewDone = 'InterviewDone',
  Offered = 'Offered',
  Hired = 'Hired',
  Rejected = 'Rejected',
  Withdrawn = 'Withdrawn',
}

export enum JobStatus {
  Open = 'Open',
  OnHold = 'OnHold',
  Closed = 'Closed',
  Filled = 'Filled',
}

// ── PAGED RESULT ────────────────────────────────────────────────────────────

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
}

// ── EMPLOYEE ────────────────────────────────────────────────────────────────

export interface EmployeeDto {
  id: string;
  isCandidate: boolean;
  employeeCode: string;
  firstName: string;
  middleName: string;
  lastName: string;
  fullName: string;
  email: string;
  phone: string;
  alternatePhone: string;
  dateOfBirth: string | null;
  gender: string;
  maritalStatus: string;
  bloodGroup: string;
  nationality: string;
  permanentAddress: string;
  currentAddress: string;
  city: string;
  state: string;
  pinCode: string;
  country: string;
  emergencyContactName: string;
  emergencyRelation: string;
  emergencyContactPhone: string;
  panNumber: string;
  aadharNumber: string;
  passportNumber: string;
  passportExpiry: string | null;
  drivingLicense: string;
  interviewStage: string;
  source: string;
  referralName: string;
  profileCreationDate: string | null;
  resumeUrl: string;
  linkedInUrl: string;
  portfolio: string;
  currentCompany: string;
  totalExperienceYears: number | null;
  previousNoticePeriodDays: number | null;
  currentCtc: number | null;
  expectedCtc: number | null;
  offeredCtc: number | null;
  offerDate: string | null;
  expectedJoiningDate: string | null;
  interviewNotes: string;
  rejectionReason: string;
  jobOpeningId: string | null;
  jobOpeningTitle: string;
  skills: string;
  primarySkill: string;
  primarySkillYears: number | null;
  languages: string;
  dateOfJoining: string | null;
  employmentType: string;
  status: string;
  organizationId: string | null;
  organizationName: string;
  departmentId: string | null;
  designationId: string | null;
  designationName: string;
  branchId: string | null;
  branchName: string;
  shiftId: string | null;
  shiftName: string;
  reportingManagerId: string | null;
  reportingManagerName: string;
  workLocationType: string;
  workEmail: string;
  role: string;
  identityUserId: string | null;
  isActive: boolean | null;
  profilePictureUrl: string;
  probationDuration: number | null;
  probationUnit: string;
  probationStartDate: string | null;
  probationEndDate: string | null;
  confirmationStatus: string;
  confirmationDate: string | null;
  noticeDuringProbationDays: number | null;
  probationNotes: string;
  noticePeriodDays: number | null;
  noticeBuyout: string;
  noticePreference: string;
  noticeStartDate: string | null;
  lastWorkingDate: string | null;
  exitReason: string;
  noticePeriodNotes: string;
  ctcAnnual: number | null;
  grossMonthly: number | null;
  basicSalary: number | null;
  hra: number | null;
  specialAllowance: number | null;
  pfApplicable: boolean | null;
  pfNumber: string;
  uanNumber: string;
  esicApplicable: boolean | null;
  esicNumber: string;
  ptState: string;
  bankName: string;
  bankAccountNumber: string;
  ifscCode: string;
  bankAccountHolder: string;
  bankBranch: string;
  bankAccountType: string;
}

export interface CreateUpdateEmployeeDto {
  isCandidate?: boolean;
  employeeCode?: string;
  firstName: string;
  middleName?: string;
  lastName: string;
  email: string;
  phone?: string;
  alternatePhone?: string;
  dateOfBirth?: string | null;
  gender?: string;
  maritalStatus?: string;
  bloodGroup?: string;
  nationality?: string;
  permanentAddress?: string;
  currentAddress?: string;
  city?: string;
  state?: string;
  pinCode?: string;
  country?: string;
  emergencyContactName?: string;
  emergencyRelation?: string;
  emergencyContactPhone?: string;
  panNumber?: string;
  aadharNumber?: string;
  passportNumber?: string;
  passportExpiry?: string | null;
  drivingLicense?: string;
  interviewStage?: string;
  source?: string;
  referralName?: string;
  resumeUrl?: string;
  linkedInUrl?: string;
  portfolio?: string;
  currentCompany?: string;
  totalExperienceYears?: number | null;
  previousNoticePeriodDays?: number | null;
  currentCtc?: number | null;
  expectedCtc?: number | null;
  offeredCtc?: number | null;
  offerDate?: string | null;
  interviewNotes?: string;
  rejectionReason?: string;
  jobOpeningId?: string | null;
  skills?: string;
  primarySkill?: string;
  primarySkillYears?: number | null;
  languages?: string;
  expectedJoiningDate?: string | null;
  employmentType?: string;
  organizationId?: string | null;
  designationId?: string | null;
  branchId?: string | null;
  shiftId?: string | null;
  reportingManagerId?: string | null;
  workLocationType?: string;
  workEmail?: string;
  role?: string;
  initialPassword?: string;
  probationDuration?: number | null;
  probationUnit?: string;
  confirmationStatus?: string;
  probationNotes?: string;
  noticePeriodDays?: number | null;
  noticeBuyout?: string;
  noticePreference?: string;
  exitReason?: string;
  noticePeriodNotes?: string;
  ctcAnnual?: number | null;
  basicSalary?: number | null;
  pfApplicable?: boolean | null;
  esicApplicable?: boolean | null;
  ptState?: string;
  pfNumber?: string;
  uanNumber?: string;
  esicNumber?: string;
  bankName?: string;
  bankAccountNumber?: string;
  ifscCode?: string;
  bankAccountHolder?: string;
  bankBranch?: string;
  bankAccountType?: string;
}

export interface EmployeeListFilterDto {
  filter?: string;
  isCandidate?: boolean | null;
  organizationId?: string | null;
  departmentId?: string | null;
  status?: string;
  employmentType?: string;
  interviewStage?: string;
  maxResultCount?: number;
  skipCount?: number;
}

export interface ConfirmProbationDto { confirmationDate?: string | null; }
export interface StartNoticeDto { noticeStartDate?: string | null; lastWorkingDate?: string | null; exitReason?: string; notes?: string; }
export interface ExitEmployeeDto { exitDate?: string | null; }

export interface EmployeeEducationDto {
  id: string;
  employeeId: string;
  institution: string;
  degree: string;
  fieldOfStudy: string;
  fromYear: number;
  toYear: number | null;
  grade: string;
  description: string;
}

export interface CreateUpdateEducationDto {
  employeeId: string;
  institution: string;
  degree: string;
  fieldOfStudy: string;
  fromYear: number;
  toYear?: number | null;
  grade?: string;
  description?: string;
}

export interface EmployeeExperienceDto {
  id: string;
  employeeId: string;
  companyName: string;
  designation: string;
  department: string;
  fromDate: string;
  toDate: string | null;
  isCurrent: boolean;
  location: string;
  description: string;
  reasonForLeaving: string;
}

export interface CreateUpdateExperienceDto {
  employeeId: string;
  companyName: string;
  designation: string;
  department?: string;
  fromDate: string;
  toDate?: string | null;
  isCurrent?: boolean;
  location?: string;
  description?: string;
  reasonForLeaving?: string;
}

export interface EmployeeDocumentDto {
  id: string;
  employeeId: string;
  documentType: string;
  fileName: string;
  filePath: string;
  fileSizeBytes: number;
  isVerified: boolean;
  expiryDate: string | null;
  notes: string;
}

export interface CreateUpdateDocumentDto {
  employeeId: string;
  documentType: string;
  fileName?: string;
  filePath?: string;
  fileSizeBytes?: number;
  isVerified?: boolean;
  expiryDate?: string | null;
  notes?: string;
}

export interface BranchDto {
  id: string;
  name: string;
  code: string;
  address: string;
  city: string;
  state: string;
  country: string;
  pinCode: string;
  phone: string;
  email: string;
  managerEmployeeId: string | null;
  managerName: string | null;
  isActive: boolean;
}

export interface CreateUpdateBranchDto {
  name: string;
  code: string;
  address?: string;
  city?: string;
  state?: string;
  country?: string;
  pinCode?: string;
  phone?: string;
  email?: string;
}

export interface AttendanceDto {
  id: string;
  employeeId: string;
  attendanceDate: string;
  checkInTime: string | null;
  checkOutTime: string | null;
  workedHours: number | null;
  status: string;
  source: string;
  isRegularized: boolean;
  notes: string;
}

export interface AttendanceSummaryDto {
  presentDays: number;
  absentDays: number;
  halfDays: number;
  totalWorkedHours: number;
  month: number;
  year: number;
}

export interface RegularizeAttendanceDto {
  checkInTime: string;
  checkOutTime: string;
  reason: string;
}

export interface LeaveDto {
  id: string;
  employeeId: string;
  employeeName: string;
  employeeCode: string;
  leaveType: string;
  fromDate: string;
  toDate: string;
  numberOfDays: number;
  reason: string;
  status: string;
  isHalfDay: boolean;
  remarks: string;
}

export interface ApplyLeaveDto {
  leaveType: string;
  fromDate: string;
  toDate: string;
  reason: string;
  isHalfDay?: boolean;
}

export interface LeaveBalanceDto {
  leaveType: string;
  allocated: number;
  taken: number;
  pending: number;
  available: number;
}

export interface ApproveRejectLeaveDto {
  status: string;
  remarks?: string;
}

export interface PayslipDto {
  id: string;
  employeeId: string;
  employeeName: string;
  periodLabel: string;
  grossSalary: number;
  totalDeductions: number;
  netPay: number;
  presentDays: number;
  basicSalary: number;
  hra: number;
  specialAllowance: number;
  totalEarnings: number;
  pfEmployee: number;
  professionalTax: number;
  tds: number;
  creationTime: string;
}

export interface PayrollRunDto {
  id: string;
  periodLabel: string;
  employeeCount: number;
  totalGross: number;
  totalNet: number;
  status: string;
  processedAt: string | null;
}

export interface SalaryStructureDto {
  annualCTC: number;
  monthlyGross: number;
  basicSalary: number;
  hra: number;
  specialAllowance: number;
  pfEmployee: number;
}

export interface SetSalaryDto {
  employeeId: string;
  grossSalary: number;
}

export interface AssetDto {
  id: string;
  assetCode: string;
  name: string;
  category: string;
  serialNumber: string;
  status: string;
  assignedDate: string | null;
  notes: string;
  employeeId: string | null;
  employeeName: string | null;
  purchaseDate: string | null;
  purchasePrice: number | null;
  vendor: string;
  warrantyExpiry: string | null;
}

export interface CreateUpdateAssetDto {
  assetCode: string;
  name: string;
  category?: string;
  serialNumber?: string;
  notes?: string;
  purchaseDate?: string | null;
  purchasePrice?: number | null;
  vendor?: string;
  warrantyExpiry?: string | null;
}

export interface AssignAssetDto {
  employeeId: string;
  notes?: string;
}

export interface TimesheetDto {
  id: string;
  employeeId: string;
  workDate: string;
  hoursWorked: number;
  projectName: string;
  taskDescription: string;
  status: string;
}

export interface CreateUpdateTimesheetDto {
  workDate: string;
  hoursWorked: number;
  projectName?: string;
  taskDescription?: string;
}

export interface HelpdeskTicketDto {
  id: string;
  ticketNumber: string;
  subject: string;
  description: string;
  category: string;
  priority: string;
  status: string;
  assignedToId: string | null;
  assignedToName: string | null;
  resolvedAt: string | null;
  notes: string;
  creationTime: string;
}

export interface CreateHelpdeskTicketDto {
  subject: string;
  description: string;
  category?: string;
  priority?: string;
}

export interface GoalDto {
  id: string;
  employeeId: string;
  title: string;
  description: string;
  targetDate: string | null;
  status: string;
  weightage: number;
  achievement: number | null;
  remarks: string;
}

export interface CreateUpdateGoalDto {
  title: string;
  description?: string;
  targetDate?: string | null;
  status?: string;
  weightage?: number;
  achievement?: number | null;
  remarks?: string;
}

export interface AppraisalDto {
  id: string;
  employeeId: string;
  period: string;
  status: string;
  selfRating: number | null;
  managerRating: number | null;
  selfRemarks: string;
  managerRemarks: string;
  finalRating: number | null;
}

export interface JobOpeningDto {
  id: string;
  title: string;
  department: string;
  location: string;
  openings: number;
  status: string;
  description: string;
  requirements: string;
  postedDate: string | null;
  closingDate: string | null;
}

export interface CreateUpdateJobOpeningDto {
  title: string;
  department?: string;
  location?: string;
  openings?: number;
  status?: string;
  description?: string;
  requirements?: string;
  closingDate?: string | null;
}

export interface OrganizationNodeDto {
  id: string;
  parentId: string | null;
  displayName: string;
  code: string;
  type: string;
  roles: OrganizationRoleDto[];
  children: OrganizationNodeDto[];
}

export interface OrganizationRoleDto {
  id: string;
  displayName: string;
}

export interface DepartmentDto {
  id: string;
  name: string;
  code: string;
  description: string;
  managerId: string | null;
  managerName: string | null;
  isActive: boolean;
}

export interface CreateUpdateDepartmentDto {
  name: string;
  code?: string;
  description?: string;
  managerId?: string | null;
}

export interface DesignationDto {
  id: string;
  name: string;
  code: string;
  departmentId: string | null;
  departmentName: string | null;
  level: number;
  description: string;
  isActive: boolean;
}

export interface CreateUpdateDesignationDto {
  name: string;
  code?: string;
  departmentId?: string | null;
  level?: number;
  description?: string;
}

export interface ShiftDto {
  id: string;
  name: string;
  startTime: string;
  endTime: string;
  workingDays: string;
  isFlexible: boolean;
  isActive: boolean;
}

export interface CreateUpdateShiftDto {
  name: string;
  startTime: string;
  endTime: string;
  workingDays?: string;
  isFlexible?: boolean;
}
