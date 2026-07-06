import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-documents-tab',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './documents-tab.component.html',
})
export class DocumentsTabComponent {
  @Input() form: any = {};
  @Input() submitted = false;
  @Input() documentTypes: string[] = [];
  @Output() deleteRecord = new EventEmitter<string>();
  /** Emitted when the user wants to view/download an attached file — parent owns the HTTP call. */
  @Output() viewFile = new EventEmitter<any>();

  private readonly maxFileSizeBytes = 10 * 1024 * 1024; // 10 MB
  private readonly allowedFileTypes = ['image/jpeg', 'image/jpg', 'image/png', 'application/pdf'];

  addDocument(): void {
    if (!this.form.documents) this.form.documents = [];
    this.form.documents = [
      ...this.form.documents,
      { documentType: '', documentNumber: '', documentReference: '', notes: '' }
    ];
  }

  removeDocument(index: number): void {
    const docs = [...(this.form.documents || [])];
    const removed = docs.splice(index, 1)[0];
    this.form.documents = docs.length ? docs : [{ documentType: '', documentNumber: '', documentReference: '', notes: '' }];
    if (removed?.id) this.deleteRecord.emit(removed.id);
  }

  onFileSelected(doc: any, event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = ''; // reset so picking the same file again still fires a change event
    if (!file) return;

    doc.fileError = '';

    if (!this.allowedFileTypes.includes(file.type)) {
      doc.fileError = 'Only JPG, PNG, or PDF files are allowed.';
      return;
    }
    if (file.size > this.maxFileSizeBytes) {
      doc.fileError = 'File is too large. Maximum size is 10 MB.';
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      const result = reader.result as string;
      // result is "data:<mime>;base64,<data>" — the backend expects raw base64, no prefix
      doc.fileContentBase64 = result.substring(result.indexOf(',') + 1);
      doc.contentType = file.type;
      doc.pickedFileName = file.name;
      doc.hasFile = true;
      doc.removeFile = false; // picking a new file cancels any pending removal
    };
    reader.onerror = () => {
      doc.fileError = 'Could not read the selected file. Please try again.';
    };
    reader.readAsDataURL(file);
  }

  removeFile(doc: any): void {
    doc.fileContentBase64 = null;
    doc.contentType = '';
    doc.pickedFileName = '';
    doc.hasFile = false;
    doc.fileError = '';
    doc.removeFile = true; // tells the parent's save logic to clear the stored file server-side
  }

  rowError(doc: any, field: string): string {
    switch (field) {
      case 'documentNumber':
        if (doc.documentNumber && !doc.documentNumber.trim()) {
          return 'This field cannot contain only spaces.';
        }
        return '';
      case 'documentReference':
        if (doc.documentReference && !doc.documentReference.trim()) {
          return 'This field cannot contain only spaces.';
        }
        return '';
      default:
        return '';
    }
  }
}
