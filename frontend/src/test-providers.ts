import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { REALTIME_CHANNEL_FACTORY } from './app/core/realtime/realtime-channel';
import { MONACO_LOADER } from './app/shared/monaco-editor/monaco-token';
import { FakeRealtimeChannel } from './app/testing/fake-realtime-channel';

/**
 * Providers aplicados a todos os testes (angular.json → test.options.providersFile).
 * O HttpClient usa o backend de testes do Angular: nenhuma chamada sai para a rede, e os
 * specs que quiserem conferir requisições injetam HttpTestingController.
 * Os hubs do SignalR usam um canal falso, e o Monaco não é carregado (o jsdom não o roda).
 */
export default [
  provideHttpClient(),
  provideHttpClientTesting(),
  provideRouter([]),
  { provide: REALTIME_CHANNEL_FACTORY, useValue: () => new FakeRealtimeChannel() },
  { provide: MONACO_LOADER, useValue: () => new Promise(() => undefined) }
];
