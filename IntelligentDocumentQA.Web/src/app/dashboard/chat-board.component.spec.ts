import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { AnswerResponse, ChatMessage } from '../core/api.models';
import { ChatApiService } from '../core/chat-api.service';
import { ChatBoardComponent } from './chat-board.component';

describe('ChatBoardComponent', () => {
  function setup() {
    const histories: Record<string, Subject<ChatMessage[]>> = { a: new Subject(), b: new Subject() };
    const answer = new Subject<AnswerResponse>();
    const api = { messages: (id: string) => histories[id], ask: vi.fn(() => answer) };
    TestBed.configureTestingModule({ providers: [{ provide: ChatApiService, useValue: api }] });
    const fixture = TestBed.createComponent(ChatBoardComponent);
    const open = async (id: string | null) => {
      fixture.componentRef.setInput('conversationId', id);
      await fixture.whenStable();
    };
    return { fixture, board: fixture.componentInstance, histories, answer, open };
  }
  const reply = (id: string): AnswerResponse => ({ answer: 'late', sources: [], conversationId: id });

  it('ignores history that arrives for a conversation that is no longer open', async () => {
    const { board, histories, open } = setup();
    await open('a');
    await open('b');
    histories['b'].next([{ role: 'user', text: 'from b' }]);
    histories['a'].next([{ role: 'user', text: 'from a' }]);
    expect(board.messages().map((message) => message.text)).toEqual(['from b']);
  });

  it('does not show a late answer in another conversation', async () => {
    const { board, histories, answer, open } = setup();
    const changed = vi.fn();
    board.conversationChanged.subscribe(changed);
    await open('a');
    board.question = 'question for a';
    board.ask();
    await open('b');
    histories['b'].next([{ role: 'user', text: 'from b' }]);
    expect(board.busy()).toBe(false);
    answer.next(reply('a'));
    expect(board.messages().map((message) => message.text)).toEqual(['from b']);
    expect(board.activeConversationId()).toBe('b');
    expect(changed).toHaveBeenCalledWith(null);
  });

  it('marks answers without sources as not based on documents', async () => {
    const { fixture, board, answer, open } = setup();
    await open(null);
    board.question = 'hi';
    board.ask();
    answer.next(reply('new'));
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Not based on your documents');
  });
});
