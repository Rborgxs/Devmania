/**
 * Carrega o Monaco só no navegador e só quando a tela do duelo abre (chunk separado do bundle
 * inicial). Os workers são módulos: o do editor e o do TypeScript, que dá a análise de JavaScript.
 */
import type { Monaco } from './monaco-token';

let loading: Promise<Monaco> | null = null;

export function loadMonaco(): Promise<Monaco> {
  if (!loading) {
    loading = (async () => {
      (self as unknown as { MonacoEnvironment: unknown }).MonacoEnvironment = {
        getWorker(_workerId: string, label: string): Worker {
          if (label === 'typescript' || label === 'javascript') {
            return new Worker(new URL('./ts.worker', import.meta.url), { type: 'module' });
          }
          if (label === 'html') {
            return new Worker(new URL('./html.worker', import.meta.url), { type: 'module' });
          }
          if (label === 'css') {
            return new Worker(new URL('./css.worker', import.meta.url), { type: 'module' });
          }
          return new Worker(new URL('./editor.worker', import.meta.url), { type: 'module' });
        }
      };
      return import('monaco-editor');
    })();
    loading.catch(() => (loading = null));
  }
  return loading;
}
