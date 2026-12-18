import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { REALTIME_CHANNEL_FACTORY } from './app/core/realtime/realtime-channel';
import { MONACO_LOADER } from './app/shared/monaco-editor/monaco-token';
import { FakeRealtimeChannel } from './app/testing/fake-realtime-channel';

export default [
  provideHttpClient(),
  provideHttpClientTesting(),
  provideRouter([]),
  { provide: REALTIME_CHANNEL_FACTORY, useValue: () => new FakeRealtimeChannel() },
  { provide: MONACO_LOADER, useValue: () => new Promise(() => undefined) }
];
