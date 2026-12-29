import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterRenderEffect,
  effect,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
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
  /** Emits after an answer is saved: its conversation id, or null if that conversation is no longer open. */
  readonly conversationChanged = output<string | null>();
  readonly messages = signal<ChatMessage[]>([]);
  readonly activeConversationId = signal<string | null>(null);
  readonly busy = signal(false);
  readonly error = signal('');
  question = '';
  private readonly scroller = viewChild.required<ElementRef<HTMLElement>>('scroller');
  /** Changes whenever another conversation is shown, so late answers can be recognised. */
  private view = 0;

  constructor(
    private readonly chatApi: ChatApiService,
    private readonly destroyRef: DestroyRef,
  ) {
    afterRenderEffect(() => {
      this.messages();
      this.busy();
      const element = this.scroller().nativeElement;
      element.scrollTop = element.scrollHeight;
    });
    effect((onCleanup) => {
      const id = this.conversationId();
      this.resetKey();
      this.activeConversationId.set(id);
      this.error.set('');
      this.messages.set([]);
      this.busy.set(false);
      this.view++;
      if (!id) return;
      const loading = untracked(() =>
        this.chatApi.messages(id).subscribe({
          // Keep a question that was asked while the history was still loading.
          next: (messages) => this.messages.update((added) => [...messages, ...added]),
          error: (error: unknown) => this.error.set(httpErrorMessage(error)),
        }),
      );
      onCleanup(() => loading.unsubscribe());
    });
  }

  useSuggestion(value: string): void {
    this.question = value;
  }

  ask(): void {
    const value = this.question.trim();
    if (!value || this.busy()) return;

    const view = this.view;
    this.messages.update((messages) => [...messages, { role: 'user', text: value }]);
    this.question = '';
    this.error.set('');
    this.busy.set(true);
    this.chatApi
      .ask(value, this.activeConversationId())
      .pipe(
        finalize(() => {
          if (view === this.view) this.busy.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.conversationChanged.emit(view === this.view ? result.conversationId : null);
          // The answer is saved on the server; it is only shown if its conversation is still open.
          if (view !== this.view) return;
          this.activeConversationId.set(result.conversationId);
          this.messages.update((messages) => [
            ...messages,
            { role: 'assistant', text: result.answer, sources: result.sources ?? [] },
          ]);
        },
        error: (error: unknown) => {
          if (view !== this.view) return;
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
