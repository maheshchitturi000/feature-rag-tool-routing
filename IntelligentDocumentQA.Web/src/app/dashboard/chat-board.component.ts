import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  afterRenderEffect,
  computed,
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
  readonly status = signal('');
  readonly answering = computed(() => this.messages().at(-1)?.streaming ?? false);
  question = '';
  private readonly scroller = viewChild.required<ElementRef<HTMLElement>>('scroller');
  private followAnswer = true;
  /** Changes whenever another conversation is shown, so late answers can be recognised. */
  private view = 0;

  constructor(
    private readonly chatApi: ChatApiService,
    private readonly destroyRef: DestroyRef,
  ) {
    afterRenderEffect(() => {
      this.messages();
      this.busy();
      if (!this.followAnswer) return;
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
      this.followAnswer = true;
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
    const asked: ChatMessage = { role: 'user', text: value };
    this.messages.update((messages) => [...messages, asked]);
    this.question = '';
    this.error.set('');
    this.status.set('Searching your documents');
    this.busy.set(true);
    this.followAnswer = true;

    const fail = (message: string) => {
      if (view !== this.view) return;
      this.messages.update((all) => all.filter((item) => item !== asked && !item.streaming));
      this.question = value;
      this.error.set(message);
    };
    this.chatApi
      .ask(value, this.activeConversationId())
      .pipe(
        finalize(() => {
          if (view === this.view) this.busy.set(false);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (event) => {
          const open = view === this.view;
          switch (event.type) {
            case 'status':
              if (open) this.status.set(event.text);
              break;
            case 'delta':
              if (open) this.showAnswer((text) => ({ text: text + event.text, streaming: true }));
              break;
            case 'done':
              this.conversationChanged.emit(open ? event.result.conversationId : null);
              // The answer is saved on the server; it is only shown if its conversation is still open.
              if (!open) return;
              this.activeConversationId.set(event.result.conversationId);
              this.showAnswer(() => ({ text: event.result.answer, sources: event.result.sources }));
              break;
            case 'error':
              fail(event.text);
          }
        },
        error: (error: unknown) => fail(httpErrorMessage(error, 'Could not get an answer.')),
      });
  }

  /** Keeps following a growing answer unless the user has scrolled up to read. */
  scrolled(): void {
    const element = this.scroller().nativeElement;
    this.followAnswer = element.scrollHeight - element.scrollTop - element.clientHeight < 60;
  }

  /** Updates the answer being written, or adds it if this is its first part. */
  private showAnswer(change: (text: string) => Omit<ChatMessage, 'role'>): void {
    this.messages.update((messages) => {
      const current = messages.at(-1);
      const rest = current?.streaming ? messages.slice(0, -1) : messages;
      return [...rest, { role: 'assistant', ...change(current?.streaming ? current.text : '') }];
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
