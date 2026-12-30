import { HttpClient, HttpDownloadProgressEvent, HttpEventType } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, defer, from, map, mergeMap } from 'rxjs';
import {
  AnswerEvent,
  ChatMessage,
  ConversationSearchResult,
  ConversationSummary,
  StoredChatMessage,
} from './api.models';
import { environment } from '../../environments/environment';

@Injectable({ providedIn: 'root' })
export class ChatApiService {
  private readonly url = `${environment.apiBaseUrl}/chat`;

  constructor(private readonly http: HttpClient) {}

  listConversations(): Observable<ConversationSummary[]> {
    return this.http.get<ConversationSummary[]>(`${this.url}/conversations`);
  }

  search(query: string): Observable<ConversationSearchResult[]> {
    return this.http.get<ConversationSearchResult[]>(`${this.url}/conversations/search`, {
      params: { query },
    });
  }

  /** Emits the parts of the answer while the server is still writing it, one per line of JSON. */
  ask(question: string, conversationId: string | null): Observable<AnswerEvent> {
    return defer(() => {
      let parsed = 0;
      return this.http
        .post(
          `${this.url}/ask`,
          { question, conversationId },
          { observe: 'events', reportProgress: true, responseType: 'text' },
        )
        .pipe(
          mergeMap((event) => {
            // Both carry everything received so far, so continue after the last complete line.
            const text =
              event.type === HttpEventType.DownloadProgress
                ? (event as HttpDownloadProgressEvent).partialText
                : event.type === HttpEventType.Response
                  ? event.body
                  : null;
            const end = (text?.lastIndexOf('\n') ?? -1) + 1;
            if (!text || end <= parsed) return from<AnswerEvent[]>([]);
            const lines = text.slice(parsed, end).split('\n').filter(Boolean);
            parsed = end;
            return from(lines.map((line) => JSON.parse(line) as AnswerEvent));
          }),
        );
    });
  }

  messages(conversationId: string): Observable<ChatMessage[]> {
    return this.http
      .get<StoredChatMessage[]>(`${this.url}/conversations/${conversationId}/messages`)
      .pipe(
        map((items) =>
          items.flatMap((item) => [
            { role: 'user' as const, text: item.question },
            {
              role: 'assistant' as const,
              text: item.answer,
              sources: this.parseSources(item.sourcesJson),
            },
          ]),
        ),
      );
  }

  private parseSources(value?: string | null) {
    if (!value) return [];
    try {
      return JSON.parse(value) as ChatMessage['sources'];
    } catch {
      return [];
    }
  }
}
