import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ChatApiService } from '../core/chat-api.service';
import { ConversationSummary } from '../core/api.models';
import { AuthApiService } from '../core/auth-api.service';
import { httpErrorMessage } from '../core/http-error-message';
import { ThemeService, themes } from '../core/theme.service';
import { BrandComponent } from '../shared/brand.component';
import { ChatBoardComponent } from './chat-board.component';
import { DocumentLibraryComponent } from './document-library.component';
import { HistorySearchComponent } from './history-search.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [BrandComponent, ChatBoardComponent, DatePipe, DocumentLibraryComponent, HistorySearchComponent],
  templateUrl: './dashboard.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardComponent implements OnInit {
  readonly conversations = signal<ConversationSummary[]>([]);
  /** The conversation the chat board was asked to load. */
  readonly selectedConversationId = signal<string | null>(null);
  /** The conversation on screen, which also covers one that was just started. */
  readonly activeConversationId = signal<string | null>(null);
  readonly themes = themes;
  readonly newConversationVersion = signal(0);
  readonly error = signal('');
  readonly title = computed(
    () =>
      this.conversations().find((item) => item.conversationId === this.activeConversationId())
        ?.conversationTitle ?? 'New conversation',
  );

  constructor(
    readonly auth: AuthApiService,
    readonly theme: ThemeService,
    private readonly chatApi: ChatApiService,
    private readonly router: Router,
  ) {}

  ngOnInit(): void {
    this.loadConversations();
  }

  loadConversations(): void {
    this.chatApi.listConversations().subscribe({
      next: (items) => this.conversations.set(items),
      error: (error: unknown) => this.error.set(httpErrorMessage(error)),
    });
  }

  conversationSaved(openConversationId: string | null): void {
    if (openConversationId) this.activeConversationId.set(openConversationId);
    this.loadConversations();
  }

  startConversation(): void {
    this.selectedConversationId.set(null);
    this.activeConversationId.set(null);
    this.newConversationVersion.update((version) => version + 1);
    this.error.set('');
  }

  openConversation(id: string): void {
    this.selectedConversationId.set(id);
    this.activeConversationId.set(id);
    this.error.set('');
  }

  signOut(): void {
    this.auth.signOut();
    void this.router.navigateByUrl('/login');
  }

  get initials(): string {
    return this.auth.user()?.fullName.trim().charAt(0).toUpperCase() || 'U';
  }
}
