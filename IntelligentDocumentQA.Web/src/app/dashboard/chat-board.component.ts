import { ChangeDetectionStrategy, Component, effect, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { ChatApiService } from '../core/chat-api.service';
import { ChatMessage } from '../core/api.models';
import { httpErrorMessage } from '../core/http-error-message';

@Component({
  selector: 'app-chat-board',
  standalone: true,
  imports: [FormsModule],
  templateUrl: './chat-board.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ChatBoardComponent {
  readonly conversationId = input<string | null>(null);
  readonly resetKey = input(0);
  readonly conversationChanged = output<void>();
  readonly messages = signal<ChatMessage[]>([]);
  readonly activeConversationId = signal<string | null>(null);
  readonly busy = signal(false);
  readonly error = signal('');
  question = '';

  constructor(private readonly chatApi: ChatApiService) {
    effect(() => {
      const id = this.conversationId();
      this.resetKey();
      this.activeConversationId.set(id);
      this.error.set('');
      if (!id) {
        this.messages.set([]);
        return;
      }
      this.chatApi.messages(id).subscribe({
        next: (messages) => this.messages.set(messages),
        error: (error: unknown) => this.error.set(httpErrorMessage(error)),
      });
    });
  }

  useSuggestion(value: string): void {
    this.question = value;
  }

  ask(): void {
    const value = this.question.trim();
    if (!value || this.busy()) return;

    this.messages.update((messages) => [...messages, { role: 'user', text: value }]);
    this.question = '';
    this.error.set('');
    this.busy.set(true);
    this.chatApi
      .ask(value, this.activeConversationId())
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: (result) => {
          this.activeConversationId.set(result.conversationId);
          this.messages.update((messages) => [
            ...messages,
            { role: 'assistant', text: result.answer, sources: result.sources ?? [] },
          ]);
          this.conversationChanged.emit();
        },
        error: (error: unknown) => {
          this.messages.update((messages) => messages.slice(0, -1));
          this.question = value;
          this.error.set(httpErrorMessage(error, 'Could not get an answer.'));
        },
      });
  }

  submitOnEnter(event: Event): void {
    const keyboard = event as KeyboardEvent;
    if (!keyboard.shiftKey) {
      keyboard.preventDefault();
      this.ask();
    }
  }
}
