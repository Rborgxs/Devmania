import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';

/**
 * Providers aplicados a todos os testes (angular.json → test.options.providersFile).
 * O HttpClient usa o backend de testes do Angular: nenhuma chamada sai para a rede, e os
 * specs que quiserem conferir requisições injetam HttpTestingController.
 */
export default [
  provideHttpClient(),
  provideHttpClientTesting(),
  provideRouter([])
];
