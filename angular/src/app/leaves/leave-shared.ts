export interface LeaveRequestRow {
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
  approverRemarks: string;
  approvedAt?: string;
  creationTime: string;
  isHalfDay?: boolean;
  halfDayType?: string;
}

export interface LeaveBalance {
  id?: string;
  employeeId?: string;
  employeeName?: string;
  employeeCode?: string;
  leaveType: string;
  year?: number;
  allocated: number;
  taken: number;
  pending: number;
  available: number;
}

export interface Toast {
  id: number;
  type: 'success' | 'error' | 'warning' | 'info';
  message: string;
}

export const LEAVE_TYPES = [
  { value: 'CasualLeave',     label: 'Casual Leave',      icon: 'fa-umbrella-beach', color: '#6366f1' },
  { value: 'SickLeave',       label: 'Sick Leave',         icon: 'fa-briefcase-medical', color: '#ef4444' },
  { value: 'EarnedLeave',     label: 'Earned Leave',       icon: 'fa-star', color: '#f59e0b' },
  { value: 'MaternityLeave',  label: 'Maternity Leave',    icon: 'fa-baby', color: '#ec4899' },
  { value: 'PaternityLeave',  label: 'Paternity Leave',    icon: 'fa-child', color: '#8b5cf6' },
  { value: 'CompOffLeave',    label: 'Comp Off',           icon: 'fa-exchange-alt', color: '#14b8a6' },
  { value: 'UnpaidLeave',     label: 'Unpaid Leave',       icon: 'fa-pause-circle', color: '#94a3b8' },
  { value: 'BereavementLeave',label: 'Bereavement Leave',  icon: 'fa-heart', color: '#64748b' },
];

export function leaveTypeLabel(val: string): string {
  return LEAVE_TYPES.find(t => t.value === val)?.label ?? val;
}

export function leaveTypeColor(val: string): string {
  return LEAVE_TYPES.find(t => t.value === val)?.color ?? '#94a3b8';
}

export function statusClass(s: string): string {
  switch (s) {
    case 'Pending':   return 'bg-warning-subtle text-warning';
    case 'Approved':  return 'bg-success-subtle text-success';
    case 'Rejected':  return 'bg-danger-subtle text-danger';
    case 'Cancelled': return 'bg-secondary-subtle text-secondary';
    default:          return 'bg-secondary-subtle text-secondary';
  }
}

export function statusIcon(s: string): string {
  switch (s) {
    case 'Pending':   return 'fa-clock';
    case 'Approved':  return 'fa-check-circle';
    case 'Rejected':  return 'fa-times-circle';
    case 'Cancelled': return 'fa-ban';
    default:          return 'fa-circle';
  }
}

export function balanceColor(b: LeaveBalance): 'success' | 'warning' | 'danger' {
  const pct = b.allocated > 0 ? b.available / b.allocated : 1;
  return pct <= 0.2 ? 'danger' : pct <= 0.5 ? 'warning' : 'success';
}

let _toastId = 0;
export function makeToast(type: Toast['type'], message: string): Toast {
  return { id: ++_toastId, type, message };
}
