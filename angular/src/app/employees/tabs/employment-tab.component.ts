import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-employment-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './employment-tab.component.html',
})
export class EmploymentTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() fieldErrors: Record<string, string> = {};
  @Input() organizations: any[] = [];
  @Input() branches: any[] = [];
  @Input() shifts: any[] = [];
  @Input() managers: any[] = [];
  @Input() designations: any[] = [];
  @Output() orgChange = new EventEmitter<void>();

  readonly maxJoiningDate = (() => {
    const d = new Date(); d.setFullYear(d.getFullYear() + 1); return d.toISOString().split('T')[0];
  })();

  get visibleBranches(): any[] {
    const cur = (this.form?.branchId || '').toString().toLowerCase();
    return this.branches.filter(b => b.isActive || (cur && b.id?.toString().toLowerCase() === cur));
  }

  get visibleShifts(): any[] {
    const cur = (this.form?.shiftId || '').toString().toLowerCase();
    return this.shifts.filter(s => s.isActive || (cur && s.id?.toString().toLowerCase() === cur));
  }

  onDeptChange(): void {
    this.orgChange.emit();
  }
}
