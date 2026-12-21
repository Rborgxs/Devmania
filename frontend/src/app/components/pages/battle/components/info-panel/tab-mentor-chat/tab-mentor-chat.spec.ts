import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { TabMentorChat } from './tab-mentor-chat';
import { BattleStateService } from '../../../../../../services/battle-state';

describe('TabMentorChat', () => {
  let http: HttpTestingController;
  let state: BattleStateService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [TabMentorChat],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()]
    });
    http = TestBed.inject(HttpTestingController);
    state = TestBed.inject(BattleStateService);
  });

  // A conversa começa com a saudação do mestre.
  const said = () => state.mentorMessages().slice(1).map(m => `${m.sender}: ${m.text}`);

  it('offers the three ready questions', () => {
    const fixture = TestBed.createComponent(TabMentorChat);
    fixture.detectChanges();
    expect(fixture.componentInstance.questions.map(q => q.key)).toEqual(['WhyFailed', 'ImproveTime', 'WhatNext']);
  });

  it('asks the server and shows the question and the answer', () => {
    const chat = TestBed.createComponent(TabMentorChat).componentInstance;

    chat.ask('WhyFailed', 'Por que meu código falhou?');
    const request = http.expectOne(r => r.url.endsWith('/mentor/chat'));
    expect(request.request.body).toEqual({ question: 'WhyFailed', questId: undefined });
    expect(chat.asking()).toBe(true);
    request.flush({ question: 'WhyFailed', text: 'Há um erro de sintaxe.', link: null });

    expect(said()).toEqual(['user: Por que meu código falhou?', 'mentor: Há um erro de sintaxe.']);
    expect(chat.asking()).toBe(false);
  });

  it('ignores a second question while the first is unanswered', () => {
    const chat = TestBed.createComponent(TabMentorChat).componentInstance;

    chat.ask('WhatNext', 'O que estudar agora?');
    chat.ask('ImproveTime', 'Como melhorar o tempo?');

    http.expectOne(r => r.url.endsWith('/mentor/chat'));
    expect(said()).toEqual(['user: O que estudar agora?']);
  });

  it('answers with the error message when the server fails', () => {
    const chat = TestBed.createComponent(TabMentorChat).componentInstance;

    chat.ask('WhatNext', 'O que estudar agora?');
    http.expectOne(r => r.url.endsWith('/mentor/chat')).flush({ detail: 'Mestre ocupado.' }, { status: 500, statusText: 'Erro' });

    expect(said()[1]).toBe('mentor: Mestre ocupado.');
    expect(chat.asking()).toBe(false);
  });
});
