import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { DocumentItem } from './api.models';

@Injectable({ providedIn: 'root' })
export class DocumentsApiService {
  private readonly url = `${environment.apiBaseUrl}/documents`;

  constructor(private readonly http: HttpClient) {}

  list(): Observable<DocumentItem[]> {
    return this.http.get<DocumentItem[]>(this.url);
  }

  upload(file: File): Observable<unknown> {
    const body = new FormData();
    body.append('file', file);
    return this.http.post(this.url, body);
  }

  delete(documentId: string): Observable<void> {
    return this.http.delete<void>(`${this.url}/${documentId}`);
  }
}
