import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-compensation-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './compensation-tab.component.html',
})
export class CompensationTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() fieldErrors: Record<string, string> = {};
  @Input() salaryStructures: any[] = [];

  get selectedStructure(): any {
    if (!this.form.salaryStructureId || !this.salaryStructures.length) return null;
    return this.salaryStructures.find(s => s.id === this.form.salaryStructureId) ?? null;
  }
}
