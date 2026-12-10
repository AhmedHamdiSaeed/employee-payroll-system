export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  code?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export class ApiProblemError extends Error {
  readonly status: number;
  readonly title: string;
  readonly detail: string;
  readonly code?: string;
  readonly traceId?: string;
  readonly fieldErrors: Record<string, string[]>;

  constructor(problem: ProblemDetails, fallbackMessage = 'An unexpected error occurred.') {
    const detail = problem.detail || problem.title || fallbackMessage;
    super(detail);
    this.name = 'ApiProblemError';
    this.status = problem.status ?? 500;
    this.title = problem.title ?? 'Request Failed';
    this.detail = detail;
    this.code = problem.code;
    this.traceId = problem.traceId;
    this.fieldErrors = problem.errors ?? {};
  }
}

