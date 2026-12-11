import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, retry, throwError, timer } from 'rxjs';
import { CHASSIS_FILES_CONFIG } from './config';
import { ReducedPhoto } from './photo-reduction';

/** What the server answers that a new attempt may change: no answer at all, a timeout, a limit of requests, an error of the server. */
export function isRetryable(error: unknown): boolean {
  if (!(error instanceof HttpErrorResponse)) {
    return false;
  }
  return error.status === 0 || error.status === 408 || error.status === 429 || error.status >= 500;
}

/**
 * Sends a reduced photo in multipart/form-data to the endpoint of the module that owns it, such as « ajouter une photo à une machine »,
 * under the field of the form that it reads. A sending that the network or the server fails is attempted again, after a wait that
 * doubles each time; a refusal of the photo (400, 403, 413...) is never attempted again.
 */
@Injectable({ providedIn: 'root' })
export class PhotoUploader {
  private readonly http = inject(HttpClient);
  private readonly config = inject(CHASSIS_FILES_CONFIG);

  upload<T>(url: string, photo: ReducedPhoto, field = 'file', onRetry?: (attempt: number) => void): Observable<T> {
    const form = new FormData();
    form.append(field, photo.blob, photo.type === 'image/webp' ? 'photo.webp' : 'photo.jpg');
    return this.http.post<T>(url, form).pipe(
      retry({
        count: this.config.retries,
        delay: (error: unknown, attempt: number) => {
          if (!isRetryable(error)) {
            return throwError(() => error);
          }
          onRetry?.(attempt);
          return timer(this.config.retryDelay * 2 ** (attempt - 1));
        },
      }),
    );
  }
}
