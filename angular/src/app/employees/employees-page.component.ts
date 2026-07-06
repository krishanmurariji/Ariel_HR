import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { EmployeeComponent } from './employee.component';
import { CandidateComponent } from './candidate.component';

@Component({
  selector: 'app-employees-page',
  standalone: true,
  imports: [CommonModule, EmployeeComponent, CandidateComponent],
  templateUrl: './employees-page.component.html',
})
export class EmployeesPageComponent {
  viewMode: 'employees' | 'candidates' = 'employees';
}
