import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';

interface AttendanceLog {
  id: string;
  employeeId: string;
  attendanceDate: string;
  checkInTime?: string;
  checkOutTime?: string;
  workedHours?: number;
  status: string;
  // Regularization info — joined from RegularizationRequest by the backend
  regularizationRequestId?: string;
  regularizationStatus?: string;       // null | 'Pending' | 'Approved' | 'Rejected'
  regularizationReason?: string;
  regularizationRequestedCheckIn?: string;
  regularizationRequestedCheckOut?: string;
  regularizationReviewerRemarks?: string;
}

interface HolidayInfo { date: string; name: string; }
interface LeaveInfo    { date: string; leaveType: string; }

interface ShiftInfo {
  id: string; name: string;
  startTime: string; endTime: string;
  workingDays: number[]; isFlexible: boolean;
  gracePeriodMinutes?: number;
}

interface DayCell {
  date: Date; dateStr: string; dayNum: number;
  isCurrentMonth: boolean; isToday: boolean;
  isWorkingDay: boolean;
  log?: AttendanceLog;
  holiday?: HolidayInfo;
  leave?: LeaveInfo;
  statusKey: string;
}

interface Toast { id: number; type: 'success'|'error'|'warning'|'info'; message: string; }

@Component({
  selector: 'app-attendance-list',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './attendance.component.html',
  styleUrl: './attendance.component.scss',
})
export class AttendanceListComponent implements OnInit {
  weekHeaders = ['Mon','Tue','Wed','Thu','Fri','Sat','Sun'];
  viewYear: number; viewMonth: number;
  calendarDays: DayCell[] = [];
  logs: AttendanceLog[] = [];
  holidays: HolidayInfo[] = [];
  approvedLeaves: LeaveInfo[] = [];
  summary: any = null;
  shift: ShiftInfo | null = null;
  shiftLoaded = false;
  loading = false;

  // Today's state — only active when viewing the current month
  todayLog: AttendanceLog | null = null;
  // Most recent log that has a check-in but no check-out (may be from a previous day)
  openLog: AttendanceLog | null = null;

  get isViewingCurrentMonth(): boolean {
    const now = new Date();
    return this.viewYear === now.getFullYear() && this.viewMonth === now.getMonth();
  }

  // True when the open check-in is from a day before today (forgotten checkout)
  get openLogIsPreviousDay(): boolean {
    if (!this.openLog) return false;
    return (this.openLog.attendanceDate?.split('T')[0] ?? '') < this.localDateStr(new Date());
  }

  get checkOutButtonTitle(): string {
    if (!this.openLogIsPreviousDay) return 'Check out for today';
    const d = this.openLog?.attendanceDate;
    if (!d) return 'Close previous day check-in';
    const dt = new Date(d);
    return `Close forgotten check-in from ${dt.toLocaleDateString('en-IN', { day: 'numeric', month: 'short' })}`;
  }

  // Check-in blocked for today if today's attendance was set via an approved regularization
  get todayRegularized(): boolean { return this.todayLog?.regularizationStatus === 'Approved'; }

  // Check-out blocked for the open log if THAT log was set via an approved regularization
  // (openLog may be from a previous day, so we check its own status — not today's)
  get openLogRegularized(): boolean { return this.openLog?.regularizationStatus === 'Approved'; }

  // canCheckIn: block if there is ANY open (unclosed) check-in, including from a previous day
  get canCheckIn()  { return this.isViewingCurrentMonth && !this.todayRegularized && !this.openLog; }
  // canCheckOut: show whenever there is an open, non-regularized check-in (even from a previous day)
  get canCheckOut() { return this.isViewingCurrentMonth && !this.openLogRegularized && !!this.openLog; }
  get todayDone()   { return this.isViewingCurrentMonth && (this.todayRegularized || (!!this.todayLog?.checkInTime && !!this.todayLog?.checkOutTime)); }

  // Submission guards — prevent duplicate API calls on rapid clicks
  isCheckingIn  = false;
  isCheckingOut = false;

  // Late / early-checkout modals
  showLateModal = false;
  lateMinutes = 0;
  showEarlyModal = false;
  earlyMinutes = 0;

  // Regularize
  regularizeCell: DayCell | null = null;
  regDate = '';
  regCheckIn = '09:00';
  regCheckOut = '18:00';
  regReason = '';
  regReasonTouched = false;
  regSubmitting = false;
  editingRegRequestId: string | null = null;

  // Hover tooltip
  hoveredCell: DayCell | null = null;

  // Toasts
  toasts: Toast[] = [];
  private _tid = 0;

  canRegularizePermission = false;

  constructor(private rest: RestService, private permission: PermissionService) {
    const now = new Date();
    this.viewYear = now.getFullYear();
    this.viewMonth = now.getMonth();
  }

  ngOnInit() {
    this.canRegularizePermission = this.permission.getGrantedPolicy('ArielHR.Inbox.Regularization');
    this.loadShift();
    this.loadData();
  }

  // ── Shift ──────────────────────────────────────────────────────────────────
  loadShift() {
    this.rest.request<any,any>({ method:'GET', url:'/api/app/employee/my-profile' })
      .subscribe({
        next: emp => {
          if (emp?.shiftId) {
            this.rest.request<any,any>({ method:'GET', url:`/api/app/shift/${emp.shiftId}` })
              .subscribe({
                next: s => {
                  this.shift = { id:s.id, name:s.name, startTime:s.startTime, endTime:s.endTime,
                    workingDays: this.parseWorkingDays(s.workingDays), isFlexible:s.isFlexible };
                  this.shiftLoaded = true;
                  this.buildCalendar();
                },
                error: () => { this.shiftLoaded = true; this.buildCalendar(); }
              });
          } else {
            this.shiftLoaded = true; this.buildCalendar();
          }
        },
        error: () => { this.shiftLoaded = true; this.buildCalendar(); }
      });
  }

  parseWorkingDays(raw: any): number[] {
    try {
      if (Array.isArray(raw)) return raw;
      const p = JSON.parse(raw);
      return Array.isArray(p) ? p : [1,2,3,4,5];
    } catch { return [1,2,3,4,5]; }
  }

  isShiftWorkingDay(d: Date): boolean {
    if (!this.shift) return true;
    const js = d.getDay();
    return this.shift.workingDays.includes(js === 0 ? 7 : js);
  }

  get shiftLabel(): string {
    if (!this.shift) return '';
    return `${this.shift.name} · ${this.shift.startTime.slice(0,5)} – ${this.shift.endTime.slice(0,5)}`;
  }

  // ── Navigation ─────────────────────────────────────────────────────────────
  get monthLabel() {
    return new Date(this.viewYear, this.viewMonth, 1)
      .toLocaleString('en-IN', { month:'long', year:'numeric' });
  }

  prevMonth() {
    if (this.viewMonth===0){ this.viewYear--; this.viewMonth=11; } else this.viewMonth--;
    this.loadData();
  }
  nextMonth() {
    if (this.viewMonth===11){ this.viewYear++; this.viewMonth=0; } else this.viewMonth++;
    this.loadData();
  }

  // ── Data Load ──────────────────────────────────────────────────────────────
  loadData() {
    this.loading = true;
    const m  = String(this.viewMonth+1).padStart(2,'0');
    const lastDay = new Date(this.viewYear, this.viewMonth+1, 0).getDate();
    const to   = `${this.viewYear}-${m}-${String(lastDay).padStart(2,'0')}`;

    // When viewing the current month, extend the lookback by 3 days before the 1st so we
    // can detect a forgotten check-in from the last days of the previous month.
    let from: string;
    if (this.isViewingCurrentMonth) {
      const lookback = new Date(this.viewYear, this.viewMonth, 1);
      lookback.setDate(lookback.getDate() - 3);
      from = this.localDateStr(lookback);
    } else {
      from = `${this.viewYear}-${m}-01`;
    }

    // Single call — attendance logs now carry all regularization info via FK join
    this.rest.request<any,any>({ method:'GET', url:'/api/app/attendance',
        params:{ fromDate:from, toDate:to, maxResultCount:200 } })
      .subscribe({
        next: r => {
          this.logs = r.items || [];
          const todayStr = this.localDateStr(new Date());
          this.todayLog = this.logs.find(l => l.attendanceDate?.split('T')[0] === todayStr) ?? null;
          // Find the most recent open check-in (checked in, not yet checked out) — may be from a previous day
          this.openLog = [...this.logs]
            .filter(l => l.checkInTime && !l.checkOutTime)
            .sort((a, b) => (b.attendanceDate ?? '').localeCompare(a.attendanceDate ?? ''))[0] ?? null;
          this.buildCalendar(); this.loading = false;
        },
        error: () => { this.loading=false; this.buildCalendar(); }
      });

    // Holidays
    this.rest.request<any,any>({ method:'GET', url:'/api/app/holiday',
        params:{ year:this.viewYear, isActive:true, maxResultCount:100 } })
      .subscribe({ next: r => { this.holidays=(r.items||[]).map((h:any)=>({ date:h.date?.split('T')[0]??'', name:h.name })); this.buildCalendar(); }, error:()=>{} });

    // Approved leaves
    this.rest.request<any,any>({ method:'GET', url:'/api/app/leave/my-leaves',
        params:{ maxResultCount:100 } })
      .subscribe({
        next: r => {
          this.approvedLeaves = [];
          (r.items||[]).filter((l:any)=>l.status==='Approved').forEach((lv:any)=>{
            const from = new Date(lv.fromDate); const to = new Date(lv.toDate);
            for(const d = new Date(from); d<=to; d.setDate(d.getDate()+1))
              this.approvedLeaves.push({ date:this.localDateStr(d), leaveType:lv.leaveType });
          });
          this.buildCalendar();
        }, error:()=>{}
      });

    // Summary
    this.rest.request<any,any>({ method:'GET',
        url:`/api/app/attendance/monthly-summary?month=${this.viewMonth+1}&year=${this.viewYear}` })
      .subscribe({ next: r => this.summary=r, error:()=>{} });
  }

  // ── Calendar Build ─────────────────────────────────────────────────────────
  buildCalendar() {
    const today = new Date(); today.setHours(0,0,0,0);
    const first = new Date(this.viewYear, this.viewMonth, 1);
    const last  = new Date(this.viewYear, this.viewMonth+1, 0);

    const logMap = new Map<string, AttendanceLog>();
    this.logs.forEach(l => logMap.set(l.attendanceDate?.split('T')[0]??'', l));

    const holMap = new Map<string, HolidayInfo>();
    this.holidays.forEach(h => holMap.set(h.date, h));

    const leaveMap = new Map<string, LeaveInfo>();
    this.approvedLeaves.forEach(lv => { if (!leaveMap.has(lv.date)) leaveMap.set(lv.date, lv); });

    // Start from Monday of first week
    let dow = first.getDay(); dow = dow===0?6:dow-1;
    const start = new Date(first); start.setDate(start.getDate()-dow);

    const cells: DayCell[] = [];
    const cur = new Date(start);

    while (cur<=last || cells.length%7!==0) {
      const ds = this.localDateStr(new Date(cur));
      const isCur = cur.getMonth()===this.viewMonth;
      const isToday = cur.getTime()===today.getTime();
      const isFuture = cur>today;
      const isWorking = this.isShiftWorkingDay(new Date(cur));
      const log = logMap.get(ds);
      const holiday = holMap.get(ds);
      const leave = leaveMap.get(ds);

      let sk = 'blank';
      if (isCur) {
        if (holiday)                              sk = 'holiday';
        else if (leave)                           sk = 'leave';
        else if (this.shift && !isWorking)        sk = 'off';
        else if (isFuture)                        sk = 'future';
        else if (log?.checkInTime && log?.checkOutTime) {
          const s = log.status?.toLowerCase();
          if (s==='halfday') sk='halfday'; else if (s==='wfh') sk='wfh'; else sk='present';
        }
        else if (log?.checkInTime && !log?.checkOutTime) sk = 'partial';
        else if (isWorking || !this.shift)        sk = 'absent';
        else                                      sk = 'off';
      }

      cells.push({ date:new Date(cur), dateStr:ds, dayNum:cur.getDate(),
        isCurrentMonth:isCur, isToday, isWorkingDay:isWorking, log, holiday, leave, statusKey:sk });
      cur.setDate(cur.getDate()+1);
      if (cells.length>42) break;
    }
    this.calendarDays = cells;
  }

  // ── Check In ───────────────────────────────────────────────────────────────
  doCheckIn() {
    if (this.isCheckingIn) return;
    this.isCheckingIn = true;
    this.rest.request<any,any>({ method:'POST', url:'/api/app/attendance/check-in', body:{} }, { skipHandleError: true })
      .subscribe({
        next: log => {
          this.isCheckingIn = false;
          this.todayLog = log;
          const late = this.calcLateMinutes();
          if (late > 0) { this.lateMinutes = late; this.showLateModal = true; }
          else this.showToast('success', 'Checked in successfully!');
          this.loadData();
        },
        error: (err:any) => {
          this.isCheckingIn = false;
          const msg = err?.error?.error?.message||'';
          const code = err?.error?.error?.code||'';
          if (code === 'ArielHR:AlreadyCheckedIn' || msg.includes('AlreadyCheckedIn')) this.showToast('warning','You are already checked in for today.');
          else if (msg.includes('unfinished check-in')) this.showToast('warning', msg);
          else this.showToast('error', msg||'Check-in failed.');
        }
      });
  }

  calcLateMinutes(): number {
    if (!this.shift || this.shift.isFlexible) return 0;
    const [h, m] = this.shift.startTime.split(':').map(Number);
    const grace = this.shift.gracePeriodMinutes ?? 5; // use configured grace, not hardcoded 5
    const shiftStart = new Date();
    shiftStart.setHours(h, m + grace, 0, 0);
    const diff = new Date().getTime() - shiftStart.getTime();
    return diff > 0 ? Math.floor(diff / 60000) : 0;
  }

  // ── Check Out ──────────────────────────────────────────────────────────────
  tryCheckOut() {
    // Skip early-checkout warning when closing a previous day's forgotten check-in
    if (this.openLogIsPreviousDay) { this.doCheckOut(); return; }
    const early = this.calcEarlyMinutes();
    if (early>0) { this.earlyMinutes=early; this.showEarlyModal=true; }
    else this.doCheckOut();
  }

  calcEarlyMinutes(): number {
    if (!this.shift||this.shift.isFlexible) return 0;
    const [h,m] = this.shift.endTime.split(':').map(Number);
    const shiftEnd = new Date(); shiftEnd.setHours(h,m,0,0);
    const diff = shiftEnd.getTime()-new Date().getTime();
    return diff>0 ? Math.floor(diff/60000) : 0;
  }

  doCheckOut() {
    if (this.isCheckingOut) return;
    this.isCheckingOut = true;
    this.showEarlyModal = false;
    const wasPreviousDay = this.openLogIsPreviousDay;
    this.rest.request<any,any>({ method:'POST', url:'/api/app/attendance/check-out', body:{} }, { skipHandleError: true })
      .subscribe({
        next: log => {
          this.isCheckingOut = false;
          this.openLog = null;
          const logDate = log.attendanceDate?.split('T')[0];
          if (logDate === this.localDateStr(new Date())) this.todayLog = log;
          if (wasPreviousDay) {
            this.showToast('warning',
              'Previous day\'s check-in has been closed. Your manager will see the corrected time — regularize if needed.');
          } else {
            this.showToast('success', 'Checked out successfully. Have a great evening!');
          }
          this.loadData();
        },
        error: (err:any) => {
          this.isCheckingOut = false;
          const msg = err?.error?.error?.message||'';
          const code = err?.error?.error?.code||'';
          if (code === 'ArielHR:NotCheckedIn' || msg.includes('NotCheckedIn')) this.showToast('warning','Please check in first.');
          else if (msg.includes('AlreadyCheckedOut')) this.showToast('warning','You have already checked out today.');
          else this.showToast('error', msg||'Check-out failed.');
        }
      });
  }

  // ── Regularize ─────────────────────────────────────────────────────────────
  openRegularize(cell: DayCell) {
    if (!this.canRegularize(cell)) return;
    this.regularizeCell = cell;
    this.regDate = cell.dateStr;
    this.editingRegRequestId = null;
    this.regReasonTouched = false;

    if (cell.log?.regularizationStatus === 'Pending') {
      // Pre-fill from existing pending request so user can edit it
      this.editingRegRequestId = cell.log.regularizationRequestId!;
      this.regReason = cell.log.regularizationReason ?? '';
      this.regCheckIn  = cell.log.regularizationRequestedCheckIn
        ? this.toTimeStr(cell.log.regularizationRequestedCheckIn)
        : (this.shift?.startTime?.slice(0,5) ?? '09:00');
      this.regCheckOut = cell.log.regularizationRequestedCheckOut
        ? this.toTimeStr(cell.log.regularizationRequestedCheckOut)
        : (this.shift?.endTime?.slice(0,5) ?? '18:00');
    } else {
      // New request — default to existing log times or shift defaults
      this.regReason = '';
      this.regCheckIn  = cell.log?.checkInTime
        ? this.toTimeStr(cell.log.checkInTime)
        : (this.shift?.startTime?.slice(0,5) ?? '09:00');
      this.regCheckOut = cell.log?.checkOutTime
        ? this.toTimeStr(cell.log.checkOutTime)
        : (this.shift?.endTime?.slice(0,5) ?? '18:00');
    }
  }

  private toTimeStr(dt: string): string {
    try {
      const d = new Date(dt);
      return `${String(d.getHours()).padStart(2,'0')}:${String(d.getMinutes()).padStart(2,'0')}`;
    } catch { return '09:00'; }
  }

  submitRegularize() {
    if (!this.regularizeCell) return;
    this.regReasonTouched = true;
    if (!this.regReason?.trim()) return;
    this.regSubmitting = true;

    const isEdit = !!this.editingRegRequestId;
    const body = isEdit
      ? {
          requestedCheckIn:  `${this.regDate}T${this.regCheckIn}:00`,
          requestedCheckOut: `${this.regDate}T${this.regCheckOut}:00`,
          reason: this.regReason,
        }
      : {
          attendanceDate:    `${this.regDate}T00:00:00`,
          requestedCheckIn:  `${this.regDate}T${this.regCheckIn}:00`,
          requestedCheckOut: `${this.regDate}T${this.regCheckOut}:00`,
          reason: this.regReason,
        };

    const req = isEdit
      ? this.rest.request({ method: 'PUT', url: `/api/app/regularization-request/${this.editingRegRequestId}`, body })
      : this.rest.request({ method: 'POST', url: '/api/app/regularization-request', body });

    req.subscribe({
      next: () => {
        this.regSubmitting = false;
        this.regularizeCell = null;
        this.editingRegRequestId = null;
        this.showToast('success', isEdit
          ? 'Regularization request updated.'
          : 'Regularization request submitted. Awaiting manager approval.');
        this.loadData();
      },
      error: (err: any) => {
        this.regSubmitting = false;
        this.showToast('error', err?.error?.error?.message || 'Regularization request failed.');
      }
    });
  }

  // Helpers

  get summaryPresent(): number {
    return this.calendarDays.filter(c => c.isCurrentMonth && (c.statusKey === 'present' || c.statusKey === 'wfh' || c.statusKey === 'halfday')).length;
  }

  get summaryAbsent(): number {
    return this.calendarDays.filter(c => c.isCurrentMonth && c.statusKey === 'absent').length;
  }

  get summaryLeave(): number {
    return this.calendarDays.filter(c => c.isCurrentMonth && c.statusKey === 'leave').length;
  }

  get summaryHoliday(): number {
    return this.calendarDays.filter(c => c.isCurrentMonth && c.statusKey === 'holiday').length;
  }

  get summaryOff(): number {
    return this.calendarDays.filter(c => c.isCurrentMonth && c.statusKey === 'off').length;
  }

  canRegularize(cell: DayCell): boolean {
    if (!this.canRegularizePermission) return false;
    if (!cell.isCurrentMonth) return false;
    if (cell.isToday) return false;
    const todayStr = this.localDateStr(new Date());
    if (cell.dateStr >= todayStr) return false;
    if (cell.holiday) return false;
    if (cell.leave) return false;
    if (cell.log?.regularizationStatus === 'Approved') return false;
    return true;
  }

  localDateStr(d: Date): string {
    return `${d.getFullYear()}-${String(d.getMonth()+1).padStart(2,'0')}-${String(d.getDate()).padStart(2,'0')}`;
  }

  fmtTime(dt: string | null | undefined): string {
    if (!dt) return '--';
    const d = new Date(dt);
    if (isNaN(d.getTime())) return '--';
    return d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', hour12: true });
  }

  regRequestStatusClass(status: string | null | undefined): Record<string, boolean> {
    return {
      'reg-badge': true,
      'reg-pending':  status === 'Pending',
      'reg-approved': status === 'Approved',
      'reg-rejected': status === 'Rejected',
    };
  }

  
  leaveTypeLabel(leaveType: string | null | undefined): string {
    if (!leaveType) return 'Leave';
    const map: Record<string, string> = {
      'CasualLeave':      'Casual Leave',
      'SickLeave':        'Sick Leave',
      'EarnedLeave':      'Earned Leave',
      'MaternityLeave':   'Maternity Leave',
      'PaternityLeave':   'Paternity Leave',
      'CompOff':          'Comp Off',
      'UnpaidLeave':      'Unpaid Leave',
      'BereavementLeave': 'Bereavement Leave',
    };
    return map[leaveType] ?? leaveType.replace(/([A-Z])/g, ' $1').trim();
  }

  showToast(type: 'success'|'error'|'warning'|'info', message: string) {
    const id = ++this._tid;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.dismissToast(id), 5000);
  }

  dismissToast(id: number) {
    this.toasts = this.toasts.filter(t => t.id !== id);
  }
}
