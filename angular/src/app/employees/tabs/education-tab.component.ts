import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-education-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './education-tab.component.html',
})
export class EducationTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  /** Emits the id of a saved education record to be deleted via API */
  @Output() deleteRecord = new EventEmitter<string>();

  readonly currentYear = new Date().getFullYear();

  rowError(edu: any, field: string): string {
    const isEmptyRow = !edu?.institution && !edu?.degree && !edu?.fieldOfStudy && !edu?.fromYear;
    if (isEmptyRow) return '';

    switch (field) {
      case 'institution':
        if (!edu.institution?.trim()) return 'Institution is required.';
        return '';
      case 'degree':
        if (!edu.degree?.trim()) return 'Degree is required.';
        return '';
      case 'fieldOfStudy':
        if (!edu.fieldOfStudy?.trim()) return 'Field of study is required.';
        return '';
      case 'fromYear':
        if (!edu.fromYear) return 'From year is required.';
        if (Number(edu.fromYear) > new Date().getFullYear()) return 'From year cannot be in the future.';
        return '';
      case 'toYear':
        if (edu.toYear) {
          if (Number(edu.toYear) > new Date().getFullYear()) return 'To year cannot be in the future.';
          if (edu.fromYear && Number(edu.toYear) < Number(edu.fromYear)) return '"To Year" cannot be before "From Year".';
        }
        return '';
      default:
        return '';
    }
  }

  addEducation(): void {
    if (!this.form.educations) this.form.educations = [];
    this.form.educations = [
      ...this.form.educations,
      { institution: '', degree: '', fieldOfStudy: '', fromYear: null, toYear: null, grade: '', description: '' }
    ];
  }

  removeEducation(index: number): void {
    const edus = [...(this.form.educations || [])];
    const removed = edus.splice(index, 1)[0];
    this.form.educations = edus;
    if (removed?.id) this.deleteRecord.emit(removed.id);
  }
}
