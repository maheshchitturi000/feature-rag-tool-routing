import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  computed,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, map, of, switchMap, tap, timer } from 'rxjs';
import { ConversationSearchResult, ConversationSummary } from '../core/api.models';
import { ChatApiService } from '../core/chat-api.service';
import { httpErrorMessage } from '../core/http-error-message';

@Component({
  selector: 'app-history-search',
  standalone: true,
  imports: [DatePipe],
  templateUrl: './history-search.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HistorySearchComponent {
  /** Shown until something is typed. */
  readonly recent = input<ConversationSummary[]>([]);
  readonly picked = output<string>();
  readonly query = signal('');
  readonly searching = signal(false);
  readonly error = signal('');
  private readonly found = signal<ConversationSearchResult[]>([]);
  private readonly typed = new Subject<string>();
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  readonly results = computed(() =>
    this.query()
      ? this.found().map((item) => ({ ...item, parts: this.highlight(item.snippet, this.query()) }))
      : this.recent()
          .slice(0, 8)
          .map((item) => ({ ...item, parts: null })),
  );

  constructor(chatApi: ChatApiService) {
    this.typed
      .pipe(
        tap((query) => {
          this.error.set('');
          this.searching.set(query.length > 0);
        }),
        // switchMap also drops the answer to an earlier, slower search.
        switchMap((query) =>
          query
            ? timer(250).pipe(
                switchMap(() => chatApi.search(query)),
                catchError((error: unknown) => {
                  this.error.set(httpErrorMessage(error, 'Search is not available right now.'));
                  return of([]);
                }),
              )
            : of([]),
        ),
        map((items) => items ?? []),
        takeUntilDestroyed(),
      )
      .subscribe((items) => {
        this.found.set(items);
        this.searching.set(false);
      });
  }

  open(): void {
    this.type('');
    this.dialog().nativeElement.showModal();
  }

  close(): void {
    this.dialog().nativeElement.close();
  }

  type(value: string): void {
    const query = value.trim();
    this.query.set(query);
    this.typed.next(query);
  }

  pick(conversationId: string | undefined): void {
    if (!conversationId || this.searching()) return;
    this.close();
    this.picked.emit(conversationId);
  }

  closeOnBackdrop(event: MouseEvent): void {
    // The dialog has no padding, so only a click on its backdrop targets the element itself.
    if (event.target === this.dialog().nativeElement) this.close();
  }

  private highlight(text: string, query: string) {
    const start = text.toLowerCase().indexOf(query.toLowerCase());
    if (start < 0) return { before: text, match: '', after: '' };
    const end = start + query.length;
    return { before: text.slice(0, start), match: text.slice(start, end), after: text.slice(end) };
  }
}
