import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-experience-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './experience-tab.component.html',
})
export class ExperienceTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Output() deleteRecord = new EventEmitter<string>();

  addExperience(): void {
    if (!this.form.experiences) this.form.experiences = [];
    this.form.experiences = [
      ...this.form.experiences,
      { companyName: '', designation: '', department: '', fromDate: '', toDate: '', isCurrent: false, location: '', description: '', reasonForLeaving: '' }
    ];
  }

  removeExperience(index: number): void {
    const exps = [...(this.form.experiences || [])];
    const removed = exps.splice(index, 1)[0];
    this.form.experiences = exps;
    if (removed?.id) this.deleteRecord.emit(removed.id);
  }

  onIsCurrentChange(exp: any): void {
    if (exp.isCurrent) {
      exp.toDate = '';
      (this.form.experiences || []).forEach((other: any) => { if (other !== exp) other.isCurrent = false; });
    }
  }

  rowError(exp: any, field: string): string {
    const isRowEmpty = !exp?.companyName && !exp?.designation && !exp?.fromDate;
    if (isRowEmpty) return '';

    switch (field) {
      case 'companyName':
        if (!exp.companyName?.trim()) return 'Company name is required.';
        return '';

      case 'designation':
        if (!exp.designation?.trim()) return 'Designation is required.';
        return '';

      case 'fromDate':
        if (!exp.fromDate) return 'From date is required.';
        if (new Date(exp.fromDate) > new Date()) return 'From date cannot be in the future.';
        return '';

      case 'toDate':
        if (exp.isCurrent) return '';
        if (exp.toDate && new Date(exp.toDate) > new Date()) return 'To date cannot be in the future.';
        if (exp.toDate && exp.fromDate && new Date(exp.toDate) < new Date(exp.fromDate)) return '"To Date" cannot be before "From Date".';
        return '';

      default:
        return '';
    }
  }
}
