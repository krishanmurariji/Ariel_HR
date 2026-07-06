import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-personal-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './personal-tab.component.html',
})
export class PersonalTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() fieldErrors: Record<string, string> = {};

  readonly maxDobDate = (() => {
    const d = new Date(); d.setFullYear(d.getFullYear() - 16); return d.toISOString().split('T')[0];
  })();
  readonly minDobDate = (() => {
    const d = new Date(); d.setFullYear(d.getFullYear() - 80); return d.toISOString().split('T')[0];
  })();

  calculateAge(dob: string): number {
    if (!dob) return 0;
    const birth = new Date(dob);
    const today = new Date();
    let age = today.getFullYear() - birth.getFullYear();
    const m = today.getMonth() - birth.getMonth();
    if (m < 0 || (m === 0 && today.getDate() < birth.getDate())) age--;
    return age;
  }
}
