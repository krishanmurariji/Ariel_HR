import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';

@Component({
  selector: 'app-performance',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './performance.component.html',
  styleUrl: './performance.component.scss',
})
export class PerformanceComponent implements OnInit {
  tab = 'goals';
  goals: any[] = [];
  goalsLoading = false;
  appraisal: any = null;
  appraisalLoading = false;

  showGoalForm = false;
  goalFormError = '';
  goalSaving = false;
  selfRating = '';
  selfComments = '';
  selfAppraisalError = '';
  selfAppraisalSaving = false;

  goalForm: any = {
    title: '', category: 'Individual', weightage: 100,
    startDate: '', dueDate: '', kpi: '', description: ''
  };

  // Toasts
  toasts: { id: number; type: 'success' | 'error' | 'warning'; message: string }[] = [];
  private _tid = 0;

  constructor(private rest: RestService) {}

  ngOnInit() { this.loadGoals(); }

  loadGoals() {
    this.goalsLoading = true;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/performance/my-goals' })
      .subscribe({
        next: r => { this.goals = Array.isArray(r) ? r : (r.items || []); this.goalsLoading = false; },
        error: () => { this.goalsLoading = false; this.showToast('error', 'Failed to load goals.'); }
      });
  }

  loadAppraisal() {
    this.appraisalLoading = true;
    const now = new Date();
    this.rest.request<any, any>({
      method: 'GET',
      url: `/api/app/performance/my-appraisal?year=${now.getFullYear()}&period=Annual`
    }).subscribe({
      next: r => { this.appraisal = r; this.appraisalLoading = false; },
      // 404 / not found is expected when no appraisal cycle exists — not an error
      error: () => { this.appraisal = null; this.appraisalLoading = false; }
    });
  }

  onTabChange(tab: string) {
    this.tab = tab;
    if (tab === 'appraisal' && !this.appraisal && !this.appraisalLoading) this.loadAppraisal();
  }

  openGoalForm() {
    const today = new Date();
    const start = `${today.getFullYear()}-${String(today.getMonth()+1).padStart(2,'0')}-${String(today.getDate()).padStart(2,'0')}`;
    const end   = `${today.getFullYear()}-12-31`;
    this.goalForm = { title: '', category: 'Individual', weightage: 100, startDate: start, dueDate: end, kpi: '', description: '' };
    this.goalFormError = '';
    this.showGoalForm = true;
  }

  saveGoal() {
    if (!this.goalForm.title?.trim()) { this.goalFormError = 'Goal title is required.'; return; }
    if (!this.goalForm.startDate)     { this.goalFormError = 'Start date is required.'; return; }
    if (!this.goalForm.dueDate)       { this.goalFormError = 'Due date is required.'; return; }
    if (this.goalForm.dueDate < this.goalForm.startDate) { this.goalFormError = 'Due date must be after start date.'; return; }
    if ((this.goalForm.weightage ?? 0) <= 0 || (this.goalForm.weightage ?? 0) > 100) {
      this.goalFormError = 'Weightage must be between 1 and 100.'; return;
    }
    this.goalFormError = '';
    this.goalSaving = true;
    this.rest.request({ method: 'POST', url: '/api/app/performance/goal', body: this.goalForm })
      .subscribe({
        next: () => { this.goalSaving = false; this.showGoalForm = false; this.showToast('success', 'Goal saved.'); this.loadGoals(); },
        error: (err: any) => { this.goalSaving = false; this.goalFormError = err?.error?.error?.message || 'Failed to save goal.'; }
      });
  }

  updateProgress(g: any) {
    if (g.progressPercent < 0 || g.progressPercent > 100) {
      this.showToast('warning', 'Progress must be between 0 and 100.'); return;
    }
    this.rest.request({
      method: 'PUT',
      url: `/api/app/performance/${g.id}/progress`,
      body: { progressPercent: g.progressPercent, achievedValue: g.achievedValue }
    }).subscribe({
      next: () => { this.showToast('success', 'Progress updated.'); this.loadGoals(); },
      error: (err: any) => this.showToast('error', err?.error?.error?.message || 'Failed to update progress.')
    });
  }

  submitSelfAppraisal() {
    // Null guard — appraisal may not exist if no cycle is open
    if (!this.appraisal?.id) {
      this.selfAppraisalError = 'No active appraisal cycle found.'; return;
    }
    if (!this.selfRating?.trim()) { this.selfAppraisalError = 'Please enter your self rating.'; return; }
    this.selfAppraisalError = '';
    this.selfAppraisalSaving = true;
    this.rest.request({
      method: 'POST',
      url: `/api/app/performance/${this.appraisal.id}/submit-self-appraisal`,
      body: { employeeSelfRating: this.selfRating, employeeComments: this.selfComments }
    }).subscribe({
      next: () => {
        this.selfAppraisalSaving = false;
        this.showToast('success', 'Self appraisal submitted successfully.');
        this.loadAppraisal();
      },
      error: (err: any) => {
        this.selfAppraisalSaving = false;
        this.selfAppraisalError = err?.error?.error?.message || 'Failed to submit self appraisal.';
      }
    });
  }

  goalStatusClass(s: string) {
    return {
      'bg-secondary-subtle text-secondary': s === 'NotStarted',
      'bg-primary-subtle text-primary':     s === 'InProgress',
      'bg-success-subtle text-success':     s === 'Completed',
      'bg-danger-subtle text-danger':       s === 'Cancelled'
    };
  }

  showToast(type: 'success' | 'error' | 'warning', message: string) {
    const id = ++this._tid;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.toasts = this.toasts.filter(t => t.id !== id), 4000);
  }
  dismissToast(id: number) { this.toasts = this.toasts.filter(t => t.id !== id); }
}
