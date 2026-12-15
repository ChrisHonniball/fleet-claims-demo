import { HttpErrorResponse } from '@angular/common/http';

/** Pulls a human readable message out of an ASP.NET Core ProblemDetails response. */
export function apiErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const body = error.error as {
      detail?: string;
      title?: string;
      errors?: Record<string, string[]>;
    } | null;
    if (body?.errors) {
      return Object.values(body.errors).flat().join(' ');
    }
    if (body?.detail || body?.title) {
      return body.detail ?? body.title ?? '';
    }
    if (error.status === 0) {
      return 'Cannot reach the claims API. Is it running?';
    }
  }
  return 'Something went wrong. Please try again.';
}
