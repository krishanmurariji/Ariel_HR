import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-hiring-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './hiring-tab.component.html',
})
export class HiringTabComponent implements OnChanges {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() fieldErrors: Record<string, string> = {};

  // Job openings lookup for the candidate hiring tab (Open only)
  @Input() jobOpenings: any[] = [];
  // When the candidate's assigned opening is now Closed/OnHold, the parent passes it here
  // so it appears pre-filled in the select but is disabled (cannot be re-selected)
  @Input() assignedClosedOpening: any = null;

  // Convert-to-employee section inputs (visible when form.createAsEmployee = true)
  @Input() organizations: any[] = [];
  @Input() branches: any[] = [];
  @Input() shifts: any[] = [];
  @Input() managers: any[] = [];
  @Input() designations: any[] = [];

  @Output() orgChange          = new EventEmitter<void>();
  @Output() jobOpeningSelected = new EventEmitter<any>();
  @Input() disableCreateAsEmployee: boolean = false;


  readonly today = new Date().toISOString().split('T')[0];

  readonly candidateStageOptions = [
    { value: 'Applied',            label: 'Applied' },
    { value: 'Shortlisted',        label: 'Shortlisted' },
    { value: 'InterviewScheduled', label: 'Interview Scheduled' },
    { value: 'InterviewDone',      label: 'Interview Done' },
    { value: 'Offered',            label: 'Offered' },
    { value: 'Hired',              label: 'Hired' },
    { value: 'Rejected',           label: 'Rejected' },
    { value: 'Withdrawn',          label: 'Withdrawn' },
  ];

  ngOnChanges(_changes: SimpleChanges): void { console.log(this.form); }

  onJobOpeningChange(): void {
    const selected = this.jobOpenings.find(j => String(j.id) === String(this.form.jobOpeningId));
    if (!selected) return;
    if (selected.departmentId)  this.form.departmentId  = selected.departmentId;
    if (selected.designationId) this.form.designationId = selected.designationId;
    if (selected.branchId)      this.form.branchId      = selected.branchId;
    if (selected.employmentType) this.form.employmentType = selected.employmentType;
    this.jobOpeningSelected.emit(selected);
  }

  onDeptChange(): void {
    this.orgChange.emit();
  }

  isOfferedOrLater(): boolean {
    return ['Offered', 'Hired'].includes(this.form.interviewStage);
  }

  isRejectedOrWithdrawn(): boolean {
    return this.form.interviewStage === 'Rejected' || this.form.interviewStage === 'Withdrawn';
  }

  get visibleBranches(): any[] {
    const cur = (this.form?.branchId || '').toString().toLowerCase();
    return this.branches.filter(b => b.isActive || (cur && b.id?.toString().toLowerCase() === cur));
  }

  get visibleShifts(): any[] {
    const cur = (this.form?.shiftId || '').toString().toLowerCase();
    return this.shifts.filter(s => s.isActive || (cur && s.id?.toString().toLowerCase() === cur));
  }
}
