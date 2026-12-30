import { HttpEventType, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AnswerEvent } from './api.models';
import { ChatApiService } from './chat-api.service';

describe('ChatApiService', () => {
  it('emits each complete line once, even when a line arrives in two parts', () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const events: AnswerEvent[] = [];
    TestBed.inject(ChatApiService)
      .ask('hi', null)
      .subscribe((event) => events.push(event));
    const request = TestBed.inject(HttpTestingController).expectOne((item) => item.url.endsWith('/ask'));
    const first = '{"type":"delta","text":"a"}\n';
    const second = '{"type":"delta","text":"b"}\n';
    const progress = (partialText: string) =>
      request.event({ type: HttpEventType.DownloadProgress, loaded: partialText.length, partialText } as never);

    progress(first + second.slice(0, 10));
    expect(events).toEqual([{ type: 'delta', text: 'a' }]);
    progress(first + second);
    request.flush(first + second);
    expect(events).toEqual([
      { type: 'delta', text: 'a' },
      { type: 'delta', text: 'b' },
    ]);
  });
});
