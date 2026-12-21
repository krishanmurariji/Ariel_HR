import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RestService } from '@abp/ng.core';

@Component({
  selector: 'app-my-profile',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './my-profile.component.html',
})
export class MyProfileComponent implements OnInit {
  loading = true;
  loadError = '';
  notAnEmployee = false;
  profile: any = null;
  // Profile pictures came from the ABP Commercial Account module (/api/account/profile-picture).
  // With the open-source Account module there is no picture API, so the template shows initials.
  profilePictureUrl: string | null = null;

  activeTab = 'overview';
  readonly tabs = [
    { key: 'overview',     label: 'Overview',    icon: 'fa-user' },
    { key: 'employment',   label: 'Employment',  icon: 'fa-briefcase' },
    { key: 'compensation', label: 'Salary & Leave', icon: 'fa-wallet' },
    { key: 'career',       label: 'Career',      icon: 'fa-graduation-cap' },
    { key: 'documents',    label: 'Documents',   icon: 'fa-file-alt' },
    { key: 'assets',       label: 'Assets',      icon: 'fa-laptop' },
  ];

  constructor(private rest: RestService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.loadError = '';
    this.notAnEmployee = false;
    // skipHandleError: the page shows the problem itself instead of ABP's blocking error popup.
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/my-profile' }, { skipHandleError: true })
      .subscribe({
        next: (r: any) => {
          this.profile = r;
          this.loading = false;
        },
        error: (err: any) => {
          this.loading = false;
          // Accounts such as the tenant "admin" are not employees; that is a normal state, not an error.
          this.notAnEmployee = err?.error?.error?.code === 'ArielHR:EmployeeProfileNotFound';
          this.loadError = err?.error?.error?.message || 'Could not load your profile.';
        }
      });
  }

  get e(): any { return this.profile?.employee || {}; }

  initials(name: string): string {
    return (name || '')
      .split(' ')
      .filter(w => w.length > 0)
      .slice(0, 2)
      .map(w => w[0].toUpperCase())
      .join('');
  }

  avatarColor(name: string): string {
    const colors = [
      '#4f46e5', '#0891b2', '#059669', '#d97706',
      '#dc2626', '#7c3aed', '#db2777', '#0284c7',
      '#0d9488', '#65a30d',
    ];
    let hash = 0;
    for (let i = 0; i < (name || '').length; i++) hash = name.charCodeAt(i) + ((hash << 5) - hash);
    return colors[Math.abs(hash) % colors.length];
  }

  formatDate(value: any): string {
    if (!value) return '—';
    const d = new Date(value);
    if (isNaN(d.getTime())) return '—';
    return d.toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' });
  }

  formatCurrency(value: any): string {
    if (value === null || value === undefined || value === '') return '—';
    return '₹' + Number(value).toLocaleString('en-IN', { maximumFractionDigits: 2 });
  }

  statusClass(status: string): string {
    const map: Record<string, string> = {
      Available:   'bg-success-subtle text-success',
      Assigned:    'bg-primary-subtle text-primary',
      UnderRepair: 'bg-warning-subtle text-warning',
      Disposed:    'bg-danger-subtle text-danger',
      Active:      'bg-success-subtle text-success',
      Probation:   'bg-warning-subtle text-warning',
      NoticeP:     'bg-info-subtle text-info',
      Resigned:    'bg-danger-subtle text-danger',
      Exited:      'bg-danger-subtle text-danger',
    };
    return map[status] || 'bg-secondary-subtle text-secondary';
  }

  // Opens an uploaded document in a new tab, fetching its bytes on demand — same pattern
  // used in the employee/candidate edit forms' Documents tab.
  viewFile(doc: any): void {
    if (!doc?.id) return;
    this.rest.request<any, any>({ method: 'GET', url: `/api/app/employee-document/${doc.id}/file-content` })
      .subscribe({
        next: (r: any) => this.openFileBlob(r.fileContentBase64, r.contentType),
        error: () => { this.loadError = 'Could not load the file.'; }
      });
  }

  private openFileBlob(base64: string, contentType: string): void {
    const byteChars = atob(base64);
    const byteNumbers = new Array(byteChars.length);
    for (let i = 0; i < byteChars.length; i++) byteNumbers[i] = byteChars.charCodeAt(i);
    const blob = new Blob([new Uint8Array(byteNumbers)], { type: contentType || 'application/octet-stream' });
    const url = URL.createObjectURL(blob);
    window.open(url, '_blank');
    setTimeout(() => URL.revokeObjectURL(url), 60000);
  }
}
