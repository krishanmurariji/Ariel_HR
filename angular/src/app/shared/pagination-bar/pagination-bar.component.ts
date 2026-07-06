import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-pagination-bar',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './pagination-bar.component.html',
})
export class PaginationBarComponent {
  @Input() page = 0;
  @Input() pageSize = 15;
  @Input() totalItems = 0;
  @Output() pageChange = new EventEmitter<number>();

  get showPagination(): boolean {
    return this.totalItems > this.pageSize;
  }

  get rangeStart(): number {
    return this.totalItems === 0 ? 0 : this.page * this.pageSize + 1;
  }

  get rangeEnd(): number {
    return Math.min((this.page + 1) * this.pageSize, this.totalItems);
  }

  get pages(): number[] {
    const total = Math.ceil(this.totalItems / this.pageSize);
    if (total <= 7) return Array.from({ length: total }, (_, i) => i);
    // Smart window: always show first, last, current ±2
    const set = new Set<number>([0, total - 1]);
    for (let i = Math.max(0, this.page - 2); i <= Math.min(total - 1, this.page + 2); i++) set.add(i);
    return [...set].sort((a, b) => a - b);
  }

  goPage(p: number): void {
    if (p < 0 || p > this.pages[this.pages.length - 1] || p === this.page) return;
    this.pageChange.emit(p);
  }
}
