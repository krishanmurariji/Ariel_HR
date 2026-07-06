import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService,PermissionService } from '@abp/ng.core';
import { PaginationBarComponent } from '../shared/pagination-bar/pagination-bar.component';

interface SalaryStructure {
  id: string; name: string; pfApplicable: boolean; esicApplicable: boolean; ptState: string;
  grossSalary: number; basicSalary: number; hra: number; specialAllowance: number;
  transportAllowance: number; medicalAllowance: number;
  pfEmployee: number; pfEmployer: number; esiEmployee: number; esiEmployer: number;
  professionalTax: number; tds: number; netSalary: number; ctcMonthly: number; ctcAnnual: number;
}

interface StructureForm {
  name: string; pfApplicable: boolean; esicApplicable: boolean; ptState: string;
  grossSalary: number; basicSalary: number; hra: number; specialAllowance: number;
  transportAllowance: number; medicalAllowance: number;
  pfEmployee: number; pfEmployer: number; esiEmployee: number; esiEmployer: number;
  professionalTax: number; tds: number;
}

@Component({
  selector: 'app-salary-structures',
  standalone: true,
  imports: [CommonModule, FormsModule, PaginationBarComponent],
  templateUrl: './salary-structures.component.html',
})
export class SalaryStructuresComponent implements OnInit {
 // ── Permissions ────────────────────────────────────────────────────────────
  canCreate = false;
  canEdit   = false;
  canDelete = false;

  structures: SalaryStructure[] = [];
  structuresLoading = false;
  structureError = '';

  // ── Pagination ───────────────────────────────────────────────────────────────
  page = 0;
  pageSize = 10;
  get paged(): SalaryStructure[] {
    return this.structures.slice(this.page * this.pageSize, (this.page + 1) * this.pageSize);
  }

  showStructureModal = false;
  editingStructureId: string | null = null;
  structureForm: StructureForm = this.emptyForm();
  structureFormError = '';
  structureSaving = false;

  deleteTargetId: string | null = null;
  deleteTargetName = '';
  deletingStructure = false;

  readonly PT_STATES = [
    { value: '', label: 'None / Not Applicable' },
    { value: 'Andhra Pradesh', label: 'Andhra Pradesh (Rs.200)' },
    { value: 'Assam', label: 'Assam (Rs.208)' },
    { value: 'Gujarat', label: 'Gujarat (Rs.200)' },
    { value: 'Karnataka', label: 'Karnataka (Rs.200)' },
    { value: 'Kerala', label: 'Kerala (Rs.208)' },
    { value: 'Madhya Pradesh', label: 'Madhya Pradesh (Rs.208)' },
    { value: 'Maharashtra', label: 'Maharashtra (Rs.200)' },
    { value: 'Tamil Nadu', label: 'Tamil Nadu (Rs.208)' },
    { value: 'Telangana', label: 'Telangana (Rs.200)' },
    { value: 'West Bengal', label: 'West Bengal (Rs.200)' },
  ];

  constructor(private permission: PermissionService,private rest: RestService) {}

  ngOnInit() { this.loadStructures(); 
      this.canCreate = this.permission.getGrantedPolicy('ArielHR.Payroll.SalaryStructure.Create');
    this.canEdit   = this.permission.getGrantedPolicy('ArielHR.Payroll.SalaryStructure.Edit');
    this.canDelete = this.permission.getGrantedPolicy('ArielHR.Payroll.SalaryStructure.Delete');
    
  }

  loadStructures() {
    this.structuresLoading = true;
    this.rest.request<any, any>({ method: 'GET', url: '/api/app/payroll/salary-structures' })
      .subscribe({
        next: r => { this.structures = r || []; this.structuresLoading = false; this.page = 0; },
        error: () => { this.structuresLoading = false; }
      });
  }

  openCreateStructure() {
    this.editingStructureId = null;
    this.structureForm = this.emptyForm();
    this.structureFormError = '';
    this.showStructureModal = true;
  }

  openEditStructure(s: SalaryStructure) {
    this.editingStructureId = s.id;
    this.structureForm = {
      name: s.name, pfApplicable: s.pfApplicable, esicApplicable: s.esicApplicable,
      ptState: s.ptState || '', grossSalary: s.grossSalary, basicSalary: s.basicSalary,
      hra: s.hra, specialAllowance: s.specialAllowance,
      transportAllowance: s.transportAllowance, medicalAllowance: s.medicalAllowance,
      pfEmployee: s.pfEmployee, pfEmployer: s.pfEmployer,
      esiEmployee: s.esiEmployee, esiEmployer: s.esiEmployer,
      professionalTax: s.professionalTax, tds: s.tds,
    };
    this.structureFormError = '';
    this.showStructureModal = true;
  }

  onGrossChange() {
    const gross = Number(this.structureForm.grossSalary) || 0;
    if (gross <= 0) return;
    this.structureForm.basicSalary     = this.r2(gross * 0.4);
    this.structureForm.hra             = this.r2(this.structureForm.basicSalary * 0.5);
    this.structureForm.specialAllowance = this.r2(gross - this.structureForm.basicSalary - this.structureForm.hra);
    this.recomputePF(); this.recomputeESI();
  }

  onPfApplicableChange()  { this.recomputePF(); }
  onEsicApplicableChange() { this.recomputeESI(); }
  onPtStateChange() { this.structureForm.professionalTax = this.getPtAmount(this.structureForm.ptState); }
  onBasicChange()   { this.recomputePF(); }

  recomputePF() {
    const basic = Number(this.structureForm.basicSalary) || 0;
    const pf = this.structureForm.pfApplicable ? this.r2(Math.min(basic * 0.12, 1800)) : 0;
    this.structureForm.pfEmployee = pf; this.structureForm.pfEmployer = pf;
  }

  recomputeESI() {
    const gross = Number(this.structureForm.grossSalary) || 0;
    if (this.structureForm.esicApplicable && gross <= 21000) {
      this.structureForm.esiEmployee = this.r2(gross * 0.0075);
      this.structureForm.esiEmployer = this.r2(gross * 0.0325);
    } else {
      this.structureForm.esiEmployee = 0; this.structureForm.esiEmployer = 0;
    }
  }

  get computedNet(): number {
    const f = this.structureForm;
    return this.r2((Number(f.grossSalary) || 0) - (Number(f.pfEmployee) || 0)
      - (Number(f.esiEmployee) || 0) - (Number(f.professionalTax) || 0) - (Number(f.tds) || 0));
  }

  get computedCtcMonthly(): number {
    return this.r2((Number(this.structureForm.grossSalary) || 0)
      + (Number(this.structureForm.pfEmployer) || 0)
      + (Number(this.structureForm.esiEmployer) || 0));
  }

  get computedCtcAnnual(): number { return this.r2(this.computedCtcMonthly * 12); }

  saveStructure() {
    if (!this.structureForm.name?.trim()) { this.structureFormError = 'Name is required.'; return; }
    if (!this.structureForm.grossSalary || Number(this.structureForm.grossSalary) <= 0) {
      this.structureFormError = 'Gross salary must be greater than 0.'; return;
    }
    this.structureSaving = true; this.structureFormError = '';
    const body = {
      name: this.structureForm.name.trim(),
      pfApplicable: this.structureForm.pfApplicable, esicApplicable: this.structureForm.esicApplicable,
      ptState: this.structureForm.ptState || '',
      grossSalary: Number(this.structureForm.grossSalary), basicSalary: Number(this.structureForm.basicSalary),
      hRA: Number(this.structureForm.hra), specialAllowance: Number(this.structureForm.specialAllowance),
      transportAllowance: Number(this.structureForm.transportAllowance),
      medicalAllowance: Number(this.structureForm.medicalAllowance),
      pFEmployee: Number(this.structureForm.pfEmployee), pFEmployer: Number(this.structureForm.pfEmployer),
      eSIEmployee: Number(this.structureForm.esiEmployee), eSIEmployer: Number(this.structureForm.esiEmployer),
      professionalTax: Number(this.structureForm.professionalTax), tDS: Number(this.structureForm.tds),
    };
    const req = this.editingStructureId
      ? this.rest.request({ method: 'PUT', url: `/api/app/payroll/${this.editingStructureId}/salary-structure`, body })
      : this.rest.request({ method: 'POST', url: '/api/app/payroll/salary-structure', body });
    req.subscribe({
      next: () => { this.structureSaving = false; this.showStructureModal = false; this.loadStructures(); },
      error: (err: any) => { this.structureSaving = false; this.structureFormError = err?.error?.error?.message || 'Save failed.'; }
    });
  }

  confirmDeleteStructure(s: SalaryStructure) { this.deleteTargetId = s.id; this.deleteTargetName = s.name; }

  doDeleteStructure() {
    if (!this.deleteTargetId) return;
    this.deletingStructure = true;
    this.rest.request({ method: 'DELETE', url: `/api/app/payroll/${this.deleteTargetId}/salary-structure` })
      .subscribe({
        next: () => { this.deletingStructure = false; this.deleteTargetId = null; this.loadStructures(); },
        error: (err: any) => { this.deletingStructure = false; this.structureError = err?.error?.error?.message || 'Delete failed.'; this.deleteTargetId = null; }
      });
  }

  annual(monthly: number): number { return this.r2((Number(monthly) || 0) * 12); }
  private r2(v: number): number { return Math.round(v * 100) / 100; }

  private emptyForm(): StructureForm {
    return {
      name: '', pfApplicable: true, esicApplicable: false, ptState: '',
      grossSalary: 0, basicSalary: 0, hra: 0, specialAllowance: 0,
      transportAllowance: 0, medicalAllowance: 0,
      pfEmployee: 0, pfEmployer: 0, esiEmployee: 0, esiEmployer: 0,
      professionalTax: 0, tds: 0,
    };
  }

  private getPtAmount(state: string): number {
    switch ((state || '').trim().toLowerCase()) {
      case 'maharashtra': case 'karnataka': case 'gujarat':
      case 'west bengal': case 'andhra pradesh': case 'telangana': return 200;
      case 'tamil nadu': case 'madhya pradesh': case 'assam': case 'kerala': return 208;
      default: return 0;
    }
  }
}
