import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-skills-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './skills-tab.component.html',
})
export class SkillsTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
}
