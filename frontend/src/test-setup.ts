// Setup global dos testes (angular.json → test.options.setupFiles).
// O jsdom não implementa ResizeObserver (usado pelos gráficos do ApexCharts) nem
// IntersectionObserver (usado pelas animações da landing page).
class ObserverStub {
  observe(): void {}
  unobserve(): void {}
  disconnect(): void {}
  takeRecords(): unknown[] {
    return [];
  }
}

const globals = globalThis as Record<string, unknown>;

if (!('ResizeObserver' in globals)) {
  globals['ResizeObserver'] = ObserverStub;
}

if (!('IntersectionObserver' in globals)) {
  globals['IntersectionObserver'] = ObserverStub;
}
