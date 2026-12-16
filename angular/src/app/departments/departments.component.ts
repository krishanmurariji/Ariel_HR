import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService, PermissionService } from '@abp/ng.core';

/**
 * Departments = ABP Organization Units.
 *
 * Replaces the ABP Commercial (Identity Pro) "Organization Units" page, which the
 * app used to show as "Departments". Backed by OrganizationAppService:
 *   GET    /api/app/organization/tree
 *   GET    /api/app/organization/designations   (all roles)
 *   POST   /api/app/organization                create
 *   PUT    /api/app/organization/{id}           rename
 *   DELETE /api/app/organization/{id}           delete (incl. sub-departments)
 *   PUT    /api/app/organization/{id}/roles     set designations
 *
 * Department membership is not edited here: it follows each employee's
 * Department field (EmployeeAppService keeps the OU membership in sync).
 */

export interface RoleLookupDto {
  id: string;
  displayName: string;
}

export interface OrganizationNodeDto {
  id: string;
  displayName: string;
  code: string;
  parentId: string | null;
  roles: RoleLookupDto[];
  children: OrganizationNodeDto[];
}

interface DepartmentRow {
  node: OrganizationNodeDto;
  depth: number;
  hasChildren: boolean;
}

@Component({
  selector: 'app-departments',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './departments.component.html',
})
export class DepartmentsComponent implements OnInit {

  // ── Data ─────────────────────────────────────────────────────────────────────
  tree: OrganizationNodeDto[] = [];
  allRoles: RoleLookupDto[] = [];
  loading = false;
  search = '';
  collapsed = new Set<string>();

  // ── Permissions ──────────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canDelete = false;

  // ── Create / rename modal ────────────────────────────────────────────────────
  showModal = false;
  editingId: string | null = null;
  parentForCreate: OrganizationNodeDto | null = null;
  formName = '';
  formError = '';
  saving = false;

  // ── Designations modal ───────────────────────────────────────────────────────
  rolesFor: OrganizationNodeDto | null = null;
  selectedRoleIds = new Set<string>();
  savingRoles = false;
  rolesError = '';

  // ── Delete confirmation ──────────────────────────────────────────────────────
  confirmDelete: OrganizationNodeDto | null = null;
  deleting = false;

  // ── Toasts ───────────────────────────────────────────────────────────────────
  toasts: Array<{ id: number; type: 'success' | 'error'; message: string }> = [];
  private toastCounter = 0;

  constructor(private rest: RestService, private permission: PermissionService) {}

  ngOnInit() {
    this.canCreate = this.permission.getGrantedPolicy('ArielHR.Setup.Departments.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Setup.Departments.Edit');
    this.canDelete = this.permission.getGrantedPolicy('ArielHR.Setup.Departments.Delete');
    this.load();
    this.loadRoles();
  }

  load() {
    this.loading = true;
    this.rest.request<any, OrganizationNodeDto[]>({ method: 'GET', url: '/api/app/organization/tree' })
      .subscribe({
        next: r => { this.tree = r || []; this.loading = false; },
        error: () => { this.loading = false; this.showToast('error', 'Failed to load departments.'); },
      });
  }

  private loadRoles() {
    this.rest.request<any, RoleLookupDto[]>({ method: 'GET', url: '/api/app/organization/designations' })
      .subscribe({ next: r => (this.allRoles = r || []) });
  }

  // ── Tree → flat rows (respects search + collapsed state) ────────────────────
  get rows(): DepartmentRow[] {
    const q = this.search.trim().toLowerCase();
    const out: DepartmentRow[] = [];

    // When searching, show every match together with its ancestors, fully expanded.
    const matches = (n: OrganizationNodeDto): boolean =>
      n.displayName.toLowerCase().includes(q) || n.children.some(matches);

    const walk = (nodes: OrganizationNodeDto[], depth: number) => {
      for (const node of nodes) {
        if (q && !matches(node)) continue;
        out.push({ node, depth, hasChildren: node.children.length > 0 });
        if (q || !this.collapsed.has(node.id)) {
          walk(node.children, depth + 1);
        }
      }
    };
    walk(this.tree, 0);
    return out;
  }

  get totalCount(): number {
    const count = (nodes: OrganizationNodeDto[]): number =>
      nodes.reduce((sum, n) => sum + 1 + count(n.children), 0);
    return count(this.tree);
  }

  toggle(node: OrganizationNodeDto) {
    if (this.collapsed.has(node.id)) this.collapsed.delete(node.id);
    else this.collapsed.add(node.id);
  }

  trackRow = (_: number, row: DepartmentRow) => row.node.id;

  // ── Create / rename ──────────────────────────────────────────────────────────
  openCreate(parent: OrganizationNodeDto | null = null) {
    this.editingId = null;
    this.parentForCreate = parent;
    this.formName = '';
    this.formError = '';
    this.showModal = true;
  }

  openRename(node: OrganizationNodeDto) {
    this.editingId = node.id;
    this.parentForCreate = null;
    this.formName = node.displayName;
    this.formError = '';
    this.showModal = true;
  }

  closeModal() {
    if (!this.saving) this.showModal = false;
  }

  save() {
    const name = this.formName.trim();
    if (!name) { this.formError = 'Department name is required.'; return; }

    this.saving = true;
    this.formError = '';
    const req = this.editingId
      ? this.rest.request({ method: 'PUT', url: `/api/app/organization/${this.editingId}`, body: { displayName: name } }, { skipHandleError: true })
      : this.rest.request({ method: 'POST', url: '/api/app/organization', body: { displayName: name, parentId: this.parentForCreate?.id ?? null } }, { skipHandleError: true });

    req.subscribe({
      next: () => {
        this.saving = false;
        this.showModal = false;
        if (this.parentForCreate) this.collapsed.delete(this.parentForCreate.id);
        this.showToast('success', this.editingId ? 'Department renamed.' : 'Department created.');
        this.load();
      },
      error: (err: any) => {
        this.saving = false;
        this.formError = err?.error?.error?.message || 'Failed to save. Please try again.';
      },
    });
  }

  // ── Designations ─────────────────────────────────────────────────────────────
  openRoles(node: OrganizationNodeDto) {
    this.rolesFor = node;
    this.selectedRoleIds = new Set(node.roles.map(r => r.id));
    this.rolesError = '';
  }

  closeRoles() {
    if (!this.savingRoles) this.rolesFor = null;
  }

  toggleRole(roleId: string, checked: boolean) {
    if (checked) this.selectedRoleIds.add(roleId);
    else this.selectedRoleIds.delete(roleId);
  }

  saveRoles() {
    if (!this.rolesFor) return;
    const node = this.rolesFor;
    this.savingRoles = true;
    this.rolesError = '';
    this.rest.request(
      { method: 'PUT', url: `/api/app/organization/${node.id}/roles`, body: { roleIds: [...this.selectedRoleIds] } },
      { skipHandleError: true },
    ).subscribe({
      next: () => {
        this.savingRoles = false;
        this.rolesFor = null;
        this.showToast('success', `Designations updated for "${node.displayName}".`);
        this.load();
      },
      error: (err: any) => {
        this.savingRoles = false;
        this.rolesError = err?.error?.error?.message || 'Failed to save designations.';
      },
    });
  }

  // ── Delete ───────────────────────────────────────────────────────────────────
  askDelete(node: OrganizationNodeDto) {
    this.confirmDelete = node;
  }

  doDelete() {
    if (!this.confirmDelete) return;
    const node = this.confirmDelete;
    this.deleting = true;
    this.rest.request({ method: 'DELETE', url: `/api/app/organization/${node.id}` }, { skipHandleError: true })
      .subscribe({
        next: () => {
          this.deleting = false;
          this.confirmDelete = null;
          this.showToast('success', `"${node.displayName}" deleted.`);
          this.load();
        },
        error: (err: any) => {
          this.deleting = false;
          this.confirmDelete = null;
          this.showToast('error', err?.error?.error?.message || 'Delete failed.');
        },
      });
  }

  // ── Toasts ───────────────────────────────────────────────────────────────────
  showToast(type: 'success' | 'error', message: string) {
    const id = ++this.toastCounter;
    this.toasts.push({ id, type, message });
    setTimeout(() => this.dismissToast(id), 5000);
  }

  dismissToast(id: number) {
    this.toasts = this.toasts.filter(t => t.id !== id);
  }
}
