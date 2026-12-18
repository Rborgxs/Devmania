// O jsdom não tem ResizeObserver nem IntersectionObserver.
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
