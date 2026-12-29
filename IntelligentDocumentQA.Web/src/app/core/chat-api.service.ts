import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, map } from 'rxjs';
import {
  AnswerResponse,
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

  ask(question: string, conversationId: string | null): Observable<AnswerResponse> {
    return this.http.post<AnswerResponse>(`${this.url}/ask`, { question, conversationId });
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
