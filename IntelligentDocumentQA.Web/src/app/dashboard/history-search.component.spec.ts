import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { ConversationSearchResult } from '../core/api.models';
import { ChatApiService } from '../core/chat-api.service';
import { HistorySearchComponent } from './history-search.component';

describe('HistorySearchComponent', () => {
  afterEach(() => vi.useRealTimers());

  it('shows only the latest search and opens the picked conversation', () => {
    vi.useFakeTimers();
    const responses: Record<string, Subject<ConversationSearchResult[]>> = {
      azu: new Subject(),
      azure: new Subject(),
    };
    const search = vi.fn((query: string) => responses[query]);
    TestBed.configureTestingModule({ providers: [{ provide: ChatApiService, useValue: { search } }] });
    const fixture = TestBed.createComponent(HistorySearchComponent);
    fixture.detectChanges();
    const dialog = (fixture.nativeElement as HTMLElement).querySelector('dialog')!;
    dialog.close = vi.fn();
    const component = fixture.componentInstance;
    const picked = vi.fn();
    component.picked.subscribe(picked);
    const hit = (id: string) => ({
      conversationId: id,
      conversationTitle: 'hi',
      createdDate: '2026-12-29T10:00:00',
      snippet: 'Uses Azure queues',
    });

    component.type('a');
    component.type('azu');
    vi.advanceTimersByTime(250);
    component.type('azure');
    vi.advanceTimersByTime(250);
    responses['azure'].next([hit('new')]);
    responses['azu'].next([hit('old')]);

    expect(search.mock.calls.map(([query]) => query)).toEqual(['azu', 'azure']);
    expect(component.results().map((item) => item.conversationId)).toEqual(['new']);
    expect(component.results()[0].parts).toEqual({ before: 'Uses ', match: 'Azure', after: ' queues' });
    component.pick(component.results()[0].conversationId);
    expect(dialog.close).toHaveBeenCalled();
    expect(picked).toHaveBeenCalledWith('new');
  });
});
