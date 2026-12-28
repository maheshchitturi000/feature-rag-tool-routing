import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ChatApiService } from '../core/chat-api.service';
import { ConversationSummary } from '../core/api.models';
import { AuthApiService } from '../core/auth-api.service';
import { httpErrorMessage } from '../core/http-error-message';
import { ChatBoardComponent } from './chat-board.component';
import { DocumentLibraryComponent } from './document-library.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [ChatBoardComponent, DocumentLibraryComponent, RouterLink],
  templateUrl: './dashboard.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardComponent implements OnInit {
  readonly conversations = signal<ConversationSummary[]>([]);
  readonly selectedConversationId = signal<string | null>(null);
  readonly newConversationVersion = signal(0);
  readonly error = signal('');

  constructor(
    readonly auth: AuthApiService,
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

  startConversation(): void {
    this.selectedConversationId.set(null);
    this.newConversationVersion.update((version) => version + 1);
    this.error.set('');
  }

  openConversation(id: string): void {
    this.selectedConversationId.set(id);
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
