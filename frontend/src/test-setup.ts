// O jsdom não tem ResizeObserver nem IntersectionObserver.
class ObserverStub {
  observe(): void {}
  unobserve(): void {}
  disconnect(): void {}
  takeRecords(): unknown[] {
    return [];
  }
}

// Guarda o callback e o alvo para a spec disparar um "resize" (`ResizeObserverStub.trigger`).
export class ResizeObserverStub extends ObserverStub {
  static readonly instances: ResizeObserverStub[] = [];
  readonly targets: Element[] = [];

  constructor(readonly callback: (entries: { target: Element; contentRect: { width: number; height: number } }[]) => void) {
    super();
    ResizeObserverStub.instances.push(this);
  }

  override observe(target?: Element): void {
    if (target) this.targets.push(target);
  }

  override disconnect(): void {
    this.targets.length = 0;
  }

  static trigger(target: Element, width: number, height: number): void {
    for (const observer of ResizeObserverStub.instances) {
      if (observer.targets.includes(target)) observer.callback([{ target, contentRect: { width, height } }]);
    }
  }
}

const globals = globalThis as Record<string, unknown>;

// Sempre o stub desta execução: o setup roda de novo a cada arquivo, e uma classe antiga deixaria o `trigger` sem instâncias.
globals['ResizeObserver'] = ResizeObserverStub;
globals['ResizeObserverStub'] = ResizeObserverStub;

if (!('IntersectionObserver' in globals)) {
  globals['IntersectionObserver'] = ObserverStub;
}
