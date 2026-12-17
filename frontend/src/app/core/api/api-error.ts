import { HttpErrorResponse } from '@angular/common/http';

/** Prefixo de todas as rotas da API. Em desenvolvimento, o proxy do ng serve encaminha para a API local. */
export const API_BASE = '/api/v1';

/** Corpo de erro da API (ProblemDetails, RFC 9457) com o campo "code" do DevMania. */
export interface ApiProblem {
  status?: number;
  title?: string;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
}

/** Erro já traduzido para a tela: mensagem em português e o código estável da API. */
export interface ApiErrorInfo {
  status: number;
  code: string;
  message: string;
  fieldErrors: Record<string, string[]>;
}

/** Extrai a mensagem para o jogador de qualquer erro HTTP. */
export function toApiError(error: unknown): ApiErrorInfo {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: 0, code: 'unknown', message: 'Algo deu errado. Tente de novo.', fieldErrors: {} };
  }

  if (error.status === 0) {
    return { status: 0, code: 'offline', message: 'Não foi possível falar com o servidor. Confira sua conexão.', fieldErrors: {} };
  }

  const problem = (error.error ?? {}) as ApiProblem;
  const fieldErrors = problem.errors ?? {};
  const firstFieldError = Object.values(fieldErrors).flat()[0];

  return {
    status: error.status,
    code: problem.code ?? `http_${error.status}`,
    message: firstFieldError ?? problem.detail ?? problem.title ?? 'Algo deu errado. Tente de novo.',
    fieldErrors
  };
}
