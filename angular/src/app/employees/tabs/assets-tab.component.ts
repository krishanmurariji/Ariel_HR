import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RestService } from '@abp/ng.core';

@Component({
  selector: 'app-assets-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './assets-tab.component.html',
})
export class AssetsTabComponent implements OnChanges {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() editingId: string | null = null;
  @Input() availableAssets: any[] = [];
  @Input() availableLoading = false;
  @Input() canManage = false;
  @Output() assetChanged = new EventEmitter<void>();

  availableSearch = '';
  assignedSearch = '';
  dragging: { asset: any; side: 'available' | 'assigned' } | null = null;
  dragOverSide: 'available' | 'assigned' | null = null;
  saving = false;

  constructor(private rest: RestService) {}

  ngOnChanges(changes: SimpleChanges) {
    if (changes['editingId']) {
      this.availableSearch = '';
      this.assignedSearch = '';
    }
  }

  get filteredAvailable(): any[] {
    const q = this.availableSearch.toLowerCase().trim();
    if (!q) return this.availableAssets;
    return this.availableAssets.filter(a =>
      a.name?.toLowerCase().includes(q) ||
      a.assetCode?.toLowerCase().includes(q) ||
      a.category?.toLowerCase().includes(q)
    );
  }

  get filteredAssigned(): any[] {
    const assets: any[] = this.form.assets || [];
    const q = this.assignedSearch.toLowerCase().trim();
    if (!q) return assets;
    return assets.filter(a =>
      a.name?.toLowerCase().includes(q) ||
      a.assetCode?.toLowerCase().includes(q) ||
      a.category?.toLowerCase().includes(q)
    );
  }

  onDragStart(e: DragEvent, asset: any, side: 'available' | 'assigned') {
    if (!this.canManage) { e.preventDefault(); return; }
    this.dragging = { asset, side };
    e.dataTransfer!.effectAllowed = 'move';
    e.dataTransfer!.setData('text/plain', asset.id);
  }

  onDragEnd() {
    this.dragging = null;
    this.dragOverSide = null;
  }

  onDragOver(e: DragEvent, side: 'available' | 'assigned') {
    e.preventDefault();
    e.dataTransfer!.dropEffect = 'move';
    this.dragOverSide = side;
  }

  onDragLeave(side: 'available' | 'assigned') {
    if (this.dragOverSide === side) this.dragOverSide = null;
  }

  onDropAssign(e: DragEvent) {
    e.preventDefault();
    this.dragOverSide = null;
    if (!this.canManage || !this.dragging || this.dragging.side !== 'available' || !this.editingId || this.saving) return;
    const asset = this.dragging.asset;
    this.dragging = null;
    this.saving = true;
    this.rest.request({ method: 'POST', url: `/api/app/asset/${asset.id}/assign`, body: { employeeId: this.editingId, notes: '' } })
      .subscribe({
        next: () => { this.saving = false; this.assetChanged.emit(); },
        error: (err: any) => { this.saving = false; alert(err?.error?.error?.message || 'Could not assign asset.'); }
      });
  }

  onDropReturn(e: DragEvent) {
    e.preventDefault();
    this.dragOverSide = null;
    if (!this.canManage || !this.dragging || this.dragging.side !== 'assigned' || this.saving) return;
    const asset = this.dragging.asset;
    this.dragging = null;
    this.saving = true;
    this.rest.request({ method: 'POST', url: `/api/app/asset/${asset.id}/return`, body: {} })
      .subscribe({
        next: () => { this.saving = false; this.assetChanged.emit(); },
        error: () => { this.saving = false; alert('Could not return asset.'); }
      });
  }

  categoryIcon(c: string): string {
    const map: any = { Laptop: 'fa-laptop', Mobile: 'fa-mobile-alt', Monitor: 'fa-desktop', Keyboard: 'fa-keyboard', Mouse: 'fa-mouse', Furniture: 'fa-chair', Vehicle: 'fa-car', Other: 'fa-box' };
    return map[c] || 'fa-box';
  }
}
