import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { DocumentsApiService } from '../core/documents-api.service';
import { DocumentLibraryComponent } from './document-library.component';

describe('DocumentLibraryComponent', () => {
  afterEach(() => vi.useRealTimers());

  it('keeps polling after a failed request', () => {
    vi.useFakeTimers();
    const item = { documentId: '1', documentName: 'a.pdf', processingStatus: 'Ready', uploadedDate: '' };
    const list = vi
      .fn()
      .mockReturnValueOnce(throwError(() => new Error('offline')))
      .mockReturnValue(of([item]));
    TestBed.configureTestingModule({
      providers: [{ provide: DocumentsApiService, useValue: { list } }],
    });
    const component = TestBed.createComponent(DocumentLibraryComponent).componentInstance;
    component.ngOnInit();
    expect(component.listError()).not.toBe('');
    vi.advanceTimersByTime(4000);
    expect(component.documents()).toEqual([item]);
    expect(component.listError()).toBe('');
  });
});
