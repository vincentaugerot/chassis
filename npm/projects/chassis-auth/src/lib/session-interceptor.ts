import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { CHASSIS_AUTH_CONFIG } from './config';
import { AuthNavigation } from './navigation';
import { Session } from './session';

/**
 * A 401 of the API means that the session ended, expired or was closed by the team: the person goes to the sign-in, then comes
 * back to their page. The endpoints of the session itself answer 401 to what they refuse, which the pages of chassis-auth show.
 */
export const sessionInterceptor: HttpInterceptorFn = (request, next) => {
  const config = inject(CHASSIS_AUTH_CONFIG);
  const session = inject(Session);
  const navigation = inject(AuthNavigation);
  const router = inject(Router);
  return next(request).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        !request.url.startsWith(config.apiRoot + '/')
      ) {
        session.forget();
        const signIn = navigation.signInFor(router.url);
        if (signIn) void router.navigateByUrl(signIn);
      }
      return throwError(() => error);
    }),
  );
};
