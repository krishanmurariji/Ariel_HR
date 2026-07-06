import { Component, OnInit, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';
import { catchError, EMPTY } from 'rxjs';

const ORG_ROOT_ID = '00000000-0000-0000-0000-000000000000';

// Mirrors Volo.Abp.Account.ProfilePictureSourceDto — the same DTO the app's own
// topbar avatar (Lepton theme) already uses to render a user's picture.
interface ProfilePictureSourceDto {
  type: 0 | 1 | 2; // None | Gravatar | Image
  source?: string;
  fileContent?: string; // base64, present when type === Image
}

function pictureSourceToUrl(dto: ProfilePictureSourceDto | null | undefined): string | null {
  if (!dto) return null;
  if (dto.type === 1 && dto.source) return dto.source;
  if (dto.type === 2 && dto.fileContent) return `data:image/png;base64,${dto.fileContent}`;
  return null;
}

// ── DTOs ──────────────────────────────────────────────────────────────────────
export interface HierarchyNode {
  id: string;
  identityUserId?: string;
  fullName: string;
  employeeCode?: string;
  designation?: string;
  department?: string;
  location?: string;
  profilePictureUrl?: string;
  status: string;
  directReportCount: number;
  directReports: HierarchyNode[];
  // UI state
  expanded?: boolean;
}

export interface HierarchyAncestor {
  id: string;
  fullName: string;
  employeeCode?: string;
  identityUserId?: string;
  profilePictureUrl?: string;
}

export interface HierarchyResult {
  root: HierarchyNode;
  ancestors: HierarchyAncestor[];
  totalEmployees: number;
}

@Component({
  selector: 'app-reporting-hierarchy',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './reporting-hierarchy.component.html',
  styleUrl: './reporting-hierarchy.component.scss',
})
export class ReportingHierarchyComponent implements OnInit {

  // ── State ──────────────────────────────────────────────────────────────────
  result: HierarchyResult | null = null;
  loading = false;
  searchText = '';

  private drillStack: (string | null)[] = [];
  currentRootId: string | null = null;

  // Zoom / pan
  zoomLevel = 1;
  readonly minZoom = 0.5;
  readonly maxZoom = 1.5;

  // "Me" / "My Department"
  myEmployeeId: string | null = null;
  myManagerId: string | null = null;
  private pendingFocusId: string | null = null;

  // Click-and-drag panning (the canvas hides its native scrollbar)
  isPanning = false;
  private panStartX = 0;
  private panStartY = 0;
  private panScrollLeft = 0;
  private panScrollTop = 0;

  // ── Toast ──────────────────────────────────────────────────────────────────
  toasts: { id: number; type: string; message: string }[] = [];
  private _toastId = 0;

  showToast(type: 'success' | 'error' | 'warning', message: string) {
    const id = ++this._toastId;
    this.toasts.push({ id, type, message });
    setTimeout(() => (this.toasts = this.toasts.filter(t => t.id !== id)), 4000);
  }

  dismissToast(id: number) {
    this.toasts = this.toasts.filter(t => t.id !== id);
  }

  constructor(private rest: RestService) {}

  ngOnInit() {
    this.loadHierarchy(null);
    this.loadMyProfile();
  }

  // ── Load ───────────────────────────────────────────────────────────────────
  loadHierarchy(rootId: string | null) {
    this.loading = true;
    const params: any = {};
    if (rootId) params.rootEmployeeId = rootId;

    this.rest
      .request<any, HierarchyResult>({
        method: 'GET',
        url: '/api/app/employee/reporting-hierarchy',
        params,
      })
      .subscribe({
        next: r => {
          this.result = r;
          this.expandTopLevel(r.root);
          // Load profile pictures asynchronously after rendering
          this.loadAllProfilePictures(r.root);
          r.ancestors.forEach(a => this.loadAncestorPicture(a));
          this.loading = false;

          if (this.pendingFocusId) {
            const id = this.pendingFocusId;
            this.pendingFocusId = null;
            setTimeout(() => this.focusNode(id), 80);
          }
        },
        error: (err: any) => {
          this.showToast('error', err?.error?.error?.message || 'Failed to load hierarchy.');
          this.loading = false;
        },
      });
  }

  private loadMyProfile() {
    this.rest
      .request<any, any>({ method: 'GET', url: '/api/app/employee/my-profile' })
      .pipe(catchError(() => EMPTY))
      .subscribe(emp => {
        if (!emp) return;
        this.myEmployeeId = emp.id ?? null;
        this.myManagerId = emp.reportingManagerId ?? null;
      });
  }

  // ── Profile picture loading ────────────────────────────────────────────────
  /**
   * Fetches a user's ABP profile picture the same way the app's own topbar
   * avatar does: GetProfilePictureAsync returns a small JSON DTO (Gravatar URL,
   * or a base64-encoded image) rather than a raw file stream.
   */
  private loadNodePicture(node: HierarchyNode) {
    const userId = node.identityUserId;
    if (!userId || node.profilePictureUrl) return;

    this.rest
      .request<any, ProfilePictureSourceDto>({ method: 'GET', url: `/api/account/profile-picture/${userId}` })
      .pipe(catchError(err => {
        console.warn(`[org-tree] profile picture request failed for "${node.fullName}" (identityUserId=${userId}):`, err);
        return EMPTY;
      }))
      .subscribe(dto => {
        const url = pictureSourceToUrl(dto);
        if (url) {
          node.profilePictureUrl = url;
        } else {
          console.debug(`[org-tree] "${node.fullName}" has no profile picture set`);
        }
      });
  }

  private loadAllProfilePictures(node: HierarchyNode) {
    if (node.id === ORG_ROOT_ID) {
      node.directReports.forEach(c => this.loadAllProfilePictures(c));
      return;
    }
    this.loadNodePicture(node);
    node.directReports.forEach(c => this.loadAllProfilePictures(c));
  }

  private loadAncestorPicture(anc: HierarchyAncestor) {
    if (!anc.identityUserId || anc.profilePictureUrl) return;
    this.rest
      .request<any, ProfilePictureSourceDto>({ method: 'GET', url: `/api/account/profile-picture/${anc.identityUserId}` })
      .pipe(catchError(() => EMPTY))
      .subscribe(dto => {
        const url = pictureSourceToUrl(dto);
        if (url) anc.profilePictureUrl = url;
      });
  }

  // Auto-expand first two levels
  private expandTopLevel(node: HierarchyNode, depth = 0) {
    if (depth < 2) {
      node.expanded = true;
      node.directReports.forEach(c => this.expandTopLevel(c, depth + 1));
    }
  }

  // ── Drill-down ─────────────────────────────────────────────────────────────
  drillInto(node: HierarchyNode) {
    if (!node.id || node.id === ORG_ROOT_ID) return;
    this.drillStack.push(this.currentRootId);
    this.currentRootId = node.id;
    this.loadHierarchy(node.id);
  }

  drillBack() {
    if (!this.drillStack.length) return;
    this.currentRootId = this.drillStack.pop() ?? null;
    this.loadHierarchy(this.currentRootId);
  }

  drillToAncestor(ancestor: HierarchyAncestor) {
    this.currentRootId = ancestor.id;
    this.drillStack = [];
    this.loadHierarchy(ancestor.id);
  }

  drillToTop() {
    this.drillStack = [];
    this.currentRootId = null;
    this.loadHierarchy(null);
  }

  // ── Tree ───────────────────────────────────────────────────────────────────
  toggleNode(node: HierarchyNode) {
    node.expanded = !node.expanded;
  }

  expandAll(node?: HierarchyNode) {
    const target = node ?? this.result?.root;
    if (!target) return;
    target.expanded = true;
    target.directReports.forEach(c => this.expandAll(c));
  }

  collapseAll(node?: HierarchyNode) {
    const target = node ?? this.result?.root;
    if (!target) return;
    target.expanded = false;
    target.directReports.forEach(c => this.collapseAll(c));
  }

  // ── Search ─────────────────────────────────────────────────────────────────
  matchesSearch(node: HierarchyNode): boolean {
    if (!this.searchText.trim()) return true;
    const q = this.searchText.toLowerCase();
    return (
      node.fullName.toLowerCase().includes(q) ||
      (node.employeeCode?.toLowerCase().includes(q) ?? false) ||
      (node.designation?.toLowerCase().includes(q) ?? false) ||
      (node.department?.toLowerCase().includes(q) ?? false) ||
      (node.location?.toLowerCase().includes(q) ?? false)
    );
  }

  nodeVisible(node: HierarchyNode): boolean {
    if (this.matchesSearch(node)) return true;
    return node.directReports.some(c => this.nodeVisible(c));
  }

  clearSearch() {
    this.searchText = '';
  }

  // ── Go to (My Department / Top of the Org / Me) ───────────────────────────
  goToTopOfOrg() {
    if (this.currentRootId) {
      this.drillToTop();
      return;
    }
    this.resetView();
  }

  goToMe() {
    if (!this.myEmployeeId) {
      this.showToast('warning', 'Your account is not linked to an employee record.');
      return;
    }
    this.navigateAndFocus(this.myEmployeeId);
  }

  goToMyDepartment() {
    if (!this.myManagerId) {
      this.showToast('warning', 'No reporting manager found for your account.');
      return;
    }
    this.navigateAndFocus(this.myManagerId);
  }

  private navigateAndFocus(targetId: string) {
    if (!this.result) return;
    const path = this.findPath(this.result.root, targetId);

    if (!path) {
      // Not present in the currently loaded (drilled) subtree — reload the full
      // tree first, then focus once it's loaded.
      this.pendingFocusId = targetId;
      this.drillStack = [];
      this.currentRootId = null;
      this.loadHierarchy(null);
      return;
    }

    path.forEach(n => (n.expanded = true));
    setTimeout(() => this.focusNode(targetId), 60);
  }

  private findPath(node: HierarchyNode, targetId: string): HierarchyNode[] | null {
    if (node.id === targetId) return [node];
    for (const child of node.directReports) {
      const sub = this.findPath(child, targetId);
      if (sub) return [node, ...sub];
    }
    return null;
  }

  private focusNode(id: string) {
    const el = document.getElementById('org-node-' + id);
    if (!el) return;
    el.scrollIntoView({ behavior: 'smooth', inline: 'center', block: 'center' });
    el.classList.add('flash-highlight');
    setTimeout(() => el.classList.remove('flash-highlight'), 1600);
  }

  // ── Zoom / pan ─────────────────────────────────────────────────────────────
  zoomIn() {
    this.zoomLevel = Math.min(this.maxZoom, +(this.zoomLevel + 0.1).toFixed(2));
  }

  zoomOut() {
    this.zoomLevel = Math.max(this.minZoom, +(this.zoomLevel - 0.1).toFixed(2));
  }

  resetView() {
    this.zoomLevel = 1;
    const viewport = document.getElementById('org-viewport');
    if (viewport) viewport.scrollTo({ left: 0, top: 0, behavior: 'smooth' });
  }

  // Click-and-drag panning — the viewport's native scrollbar is hidden, so this
  // is the primary way to move around the canvas (besides the wheel/trackpad).
  onPanStart(e: MouseEvent) {
    const target = e.target as HTMLElement;
    if (target.closest('.node-card, .count-badge, .goto-btn, .icon-btn, .crumb, input, button')) return;
    const viewport = document.getElementById('org-viewport');
    if (!viewport) return;
    this.isPanning = true;
    this.panStartX = e.clientX;
    this.panStartY = e.clientY;
    this.panScrollLeft = viewport.scrollLeft;
    this.panScrollTop = viewport.scrollTop;
  }

  @HostListener('window:mousemove', ['$event'])
  onPanMove(e: MouseEvent) {
    if (!this.isPanning) return;
    const viewport = document.getElementById('org-viewport');
    if (!viewport) return;
    viewport.scrollLeft = this.panScrollLeft - (e.clientX - this.panStartX);
    viewport.scrollTop = this.panScrollTop - (e.clientY - this.panStartY);
  }

  @HostListener('window:mouseup')
  onPanEnd() {
    this.isPanning = false;
  }

  // ── Export ─────────────────────────────────────────────────────────────────
  exportCsv() {
    if (!this.result) return;

    const rows: string[][] = [['Name', 'Designation', 'Department', 'Location', 'Manager']];

    const walk = (node: HierarchyNode, managerName: string) => {
      if (node.id !== ORG_ROOT_ID) {
        rows.push([node.fullName, node.designation || '', node.department || '', node.location || '', managerName]);
      }
      const nextManager = node.id === ORG_ROOT_ID ? '' : node.fullName;
      node.directReports.forEach(c => walk(c, nextManager));
    };
    walk(this.result.root, '');

    const escape = (v: string) => (/[",\n]/.test(v) ? `"${v.replace(/"/g, '""')}"` : v);
    const csv = rows.map(r => r.map(escape).join(',')).join('\r\n');

    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'organization-tree.csv';
    a.click();
    URL.revokeObjectURL(url);
  }

  // ── Helpers ────────────────────────────────────────────────────────────────
  initials(name: string): string {
    return name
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
    for (let i = 0; i < name.length; i++) hash = name.charCodeAt(i) + ((hash << 5) - hash);
    return colors[Math.abs(hash) % colors.length];
  }

  get canGoBack(): boolean {
    return this.drillStack.length > 0;
  }
}
