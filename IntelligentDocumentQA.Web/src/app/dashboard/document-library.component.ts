import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, catchError, exhaustMap, finalize, interval, startWith } from 'rxjs';
import { DocumentItem } from '../core/api.models';
import { DocumentsApiService } from '../core/documents-api.service';
import { httpErrorMessage } from '../core/http-error-message';

@Component({
  selector: 'app-document-library',
  standalone: true,
  templateUrl: './document-library.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DocumentLibraryComponent implements OnInit {
  readonly documents = signal<DocumentItem[]>([]);
  readonly selectedFile = signal<File | null>(null);
  readonly uploading = signal(false);
  readonly error = signal('');
  readonly listError = signal('');
  readonly notice = signal('');

  constructor(private readonly api: DocumentsApiService, private readonly destroyRef: DestroyRef) {}

  ngOnInit(): void {
    interval(4000)
      .pipe(
        startWith(0),
        // Handled per request: an error reaching the outer stream would end the polling.
        exhaustMap(() =>
          this.api.list().pipe(
            catchError((error: unknown) => {
              this.listError.set(httpErrorMessage(error));
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((items) => this.showDocuments(items));
  }

  chooseFile(event: Event): void {
    this.selectedFile.set((event.target as HTMLInputElement).files?.[0] ?? null);
    this.error.set('');
  }

  upload(): void {
    const file = this.selectedFile();
    if (!file || this.uploading()) return;
    this.error.set('');
    this.notice.set('');
    this.uploading.set(true);
    this.api
      .upload(file)
      .pipe(finalize(() => this.uploading.set(false)))
      .subscribe({
        next: () => {
          this.notice.set('Upload received. Processing will begin shortly.');
          this.selectedFile.set(null);
          this.refresh();
        },
        error: (error: unknown) => this.error.set(httpErrorMessage(error, 'Upload failed.')),
      });
  }

  deleteDocument(document: DocumentItem): void {
    if (!confirm(`Delete ${document.documentName}?`)) return;
    this.api.delete(document.documentId).subscribe({
      next: () => {
        this.notice.set('Document deleted.');
        this.refresh();
      },
      error: (error: unknown) => this.error.set(httpErrorMessage(error, 'Could not delete the document.')),
    });
  }

  refresh(): void {
    this.api.list().subscribe({
      next: (items) => this.showDocuments(items),
      error: (error: unknown) => this.listError.set(httpErrorMessage(error)),
    });
  }

  private showDocuments(items: DocumentItem[]): void {
    this.documents.set(items);
    this.listError.set('');
  }

  get isProcessing(): boolean {
    return this.documents().some((item) => ['Queued', 'Processing', 'Retry'].includes(item.processingStatus));
  }
}
