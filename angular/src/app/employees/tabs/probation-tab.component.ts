import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-probation-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './probation-tab.component.html',
})
export class ProbationTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() fieldErrors: Record<string, string> = {};
}
