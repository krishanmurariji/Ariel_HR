import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-address-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './address-tab.component.html',
})
export class AddressTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() fieldErrors: Record<string, string> = {};

  copyPermanentToCurrent(): void {
    this.form.currentAddress = this.form.permanentAddress;
    this.form.city = this.form.city || '';
    this.form.state = this.form.state || '';
    this.form.pinCode = this.form.pinCode || '';
  }
}
