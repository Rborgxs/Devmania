// AudioContext falso para as specs de música e blips: registra osciladores e o ganho mestre, sem som.
export class FakeParam {
  value = 1;
  readonly events: { kind: string; value: number; at: number }[] = [];
  setValueAtTime(value: number, at: number) { this.value = value; this.events.push({ kind: 'set', value, at }); return this; }
  linearRampToValueAtTime(value: number, at: number) { this.value = value; this.events.push({ kind: 'linear', value, at }); return this; }
  exponentialRampToValueAtTime(value: number, at: number) { this.events.push({ kind: 'exp', value, at }); return this; }
  cancelScheduledValues(at: number) { this.events.push({ kind: 'cancel', value: this.value, at }); return this; }
}

class FakeNode {
  connect<T>(next: T): T { return next; }
  disconnect(): void { /* nada */ }
}

export class FakeOscillator extends FakeNode {
  type = 'sine';
  readonly frequency = new FakeParam();
  readonly detune = new FakeParam();
  started: number | null = null;
  start(at: number) { this.started = at; }
  stop(_at: number) { /* nada */ }
}

export class FakeGain extends FakeNode {
  readonly gain = new FakeParam();
}

export class FakeAudioContext {
  currentTime = 0;
  sampleRate = 8000;
  state: 'running' | 'suspended' = 'running';
  readonly destination = new FakeNode();
  readonly oscillators: FakeOscillator[] = [];
  readonly gains: FakeGain[] = [];

  createOscillator() { const o = new FakeOscillator(); this.oscillators.push(o); return o; }
  createGain() { const g = new FakeGain(); this.gains.push(g); return g; }
  createBiquadFilter() { return Object.assign(new FakeNode(), { type: 'lowpass', frequency: new FakeParam() }); }
  createBufferSource() { return Object.assign(new FakeNode(), { buffer: null, start: () => undefined, stop: () => undefined }); }
  createBuffer(_channels: number, length: number) { const data = new Float32Array(length); return { getChannelData: () => data }; }
  suspend() { this.state = 'suspended'; return Promise.resolve(); }
  resume() { this.state = 'running'; return Promise.resolve(); }
}
