import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-bank-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './bank-tab.component.html',
})
export class BankTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() fieldErrors: Record<string, string> = {};

  toUpperCase(field: string): void {
    if (this.form[field]) this.form[field] = this.form[field].toUpperCase();
  }
}
