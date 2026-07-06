import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { RestService, PermissionDirective } from '@abp/ng.core';

interface DashboardSummary {
  pendingLeaveApprovals: number | null;
}

interface CelebrationItem {
  employeeName: string;
  department: string;
  profilePictureUrl: string;
  isToday: boolean;
  daysUntil: number;
  years: number;
}

interface DashboardCelebrations {
  todayBirthdays: CelebrationItem[];
  upcomingBirthdays: CelebrationItem[];
  todayAnniversaries: CelebrationItem[];
  upcomingAnniversaries: CelebrationItem[];
}

interface MyStreak {
  onTimeStreak: number;
  lateArrivalStreak: number;
  currentStreakType: string;
  currentStreakCount: number;
  streakFromDate: string;
}

interface UpcomingHoliday {
  name: string;
  date: string;
  type: string;
}

interface UpcomingLeave {
  leaveType: string;
  fromDate: string;
  toDate: string;
  numberOfDays: number;
}

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, PermissionDirective],
  templateUrl: './dashboard.component.html',
})
export class DashboardComponent implements OnInit {
  summary: DashboardSummary | null = null;
  celebrations: DashboardCelebrations | null = null;
  streak: MyStreak | null = null;
  upcomingHolidays: UpcomingHoliday[] | null = null;
  upcomingLeaves: UpcomingLeave[] | null = null;

  constructor(private rest: RestService) {}

  ngOnInit() {
    this.loadSummary();
    this.loadCelebrations();
    this.loadStreak();
    this.loadUpcomingHolidays();
    this.loadUpcomingLeaves();
  }

  loadSummary() {
    this.rest.request<any, DashboardSummary>({ method: 'GET', url: '/api/app/report/dashboard-summary' })
      .subscribe({ next: d => this.summary = d, error: () => { this.summary = { pendingLeaveApprovals: null }; } });
  }

  loadCelebrations() {
    this.rest.request<any, DashboardCelebrations>({ method: 'GET', url: '/api/app/report/dashboard-celebrations' })
      .subscribe({
        next: d => this.celebrations = d,
        error: () => { this.celebrations = { todayBirthdays: [], upcomingBirthdays: [], todayAnniversaries: [], upcomingAnniversaries: [] }; }
      });
  }

  loadStreak() {
    this.rest.request<any, MyStreak>({ method: 'GET', url: '/api/app/report/my-streak' })
      .subscribe({
        next: d => this.streak = d,
        error: () => { this.streak = { onTimeStreak: 0, lateArrivalStreak: 0, currentStreakType: 'none', currentStreakCount: 0, streakFromDate: '' }; }
      });
  }

  loadUpcomingHolidays() {
    const today = new Date();
    const years = [today.getFullYear()];
    // Also pull next year's holidays once we're within striking distance of year-end,
    // so the "upcoming" list isn't empty in November/December.
    const daysLeftInYear = Math.round((new Date(today.getFullYear(), 11, 31).getTime() - today.getTime()) / 86400000);
    if (daysLeftInYear <= 60) years.push(today.getFullYear() + 1);

    Promise.all(years.map(year =>
      this.rest.request<any, any>({ method: 'GET', url: '/api/app/holiday', params: { isActive: true, year, maxResultCount: 100 } }).toPromise()
    )).then(results => {
      const all = (results || []).flatMap((r: any) => r?.items || []);
      const todayStart = new Date(today.getFullYear(), today.getMonth(), today.getDate());
      this.upcomingHolidays = all
        .filter((h: any) => new Date(h.date) >= todayStart)
        .sort((a: any, b: any) => new Date(a.date).getTime() - new Date(b.date).getTime())
        .slice(0, 5)
        .map((h: any) => ({ name: h.name, date: h.date, type: h.type }));
    }).catch(() => { this.upcomingHolidays = []; });
  }

  loadUpcomingLeaves() {
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/leave/my-leaves', params: { maxResultCount: 100 } })
      .subscribe({
        next: r => {
          const today = new Date();
          const todayStart = new Date(today.getFullYear(), today.getMonth(), today.getDate());
          const items: any[] = r?.items || [];
          this.upcomingLeaves = items
            .filter(l => l.status === 'Approved' && new Date(l.fromDate) >= todayStart)
            .sort((a, b) => new Date(a.fromDate).getTime() - new Date(b.fromDate).getTime())
            .slice(0, 5)
            .map(l => ({ leaveType: l.leaveType, fromDate: l.fromDate, toDate: l.toDate, numberOfDays: l.numberOfDays }));
        },
        error: () => { this.upcomingLeaves = []; }
      });
  }

  initials(name: string): string {
    return (name || '?').split(' ').slice(0, 2).map(w => w[0]).join('').toUpperCase();
  }

  avatarBg(name: string): string {
    const palette = ['#6366f1','#10b981','#f59e0b','#f43f5e','#8b5cf6','#0891b2','#059669','#dc2626','#7c3aed','#0d9488'];
    return palette[(name?.charCodeAt(0) ?? 0) % palette.length];
  }

  leaveTypeLabel(type: string): string {
    return (type || '').replace(/([A-Z])/g, ' $1').trim();
  }
}
