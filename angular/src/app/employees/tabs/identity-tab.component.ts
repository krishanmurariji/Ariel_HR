import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-identity-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './identity-tab.component.html',
})
export class IdentityTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() fieldErrors: Record<string, string> = {};
  toUpperCase(field: string): void {
    if (this.form[field]) this.form[field] = this.form[field].toUpperCase();
  }
}
