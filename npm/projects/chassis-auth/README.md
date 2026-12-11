# @vincentaugerot/chassis-auth

The session of an Angular application whose API keeps it in a cookie: no token in the browser. It reads the member of the session before the first page, guards the pages of members and of the sign-in, sends a person whose session ended to the sign-in and back to their page, and wraps the endpoints of the sign-in, the invitations and the passwords. A limit of the API (429) never signs anyone out. No page: the pages of the sign-in belong to the application, in its own design.

```ts
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideChassisAuth, sessionInterceptor, signedInGuard, signedOutGuard } from '@vincentaugerot/chassis-auth';

export const appConfig: ApplicationConfig = {
  providers: [
    provideHttpClient(withInterceptors([sessionInterceptor])),
    provideChassisAuth({ appName: 'My application', signIn: { route: '/sign-in' } }),
    provideRouter([
      { path: 'sign-in', canActivate: [signedOutGuard], loadComponent: () => import('./sign-in') },
      { path: '', canActivate: [signedInGuard], loadChildren: () => import('./pages') },
    ]),
  ],
};
```

The API serves `GET /me`, `POST /login`, `POST /logout`, the invitations and the passwords under `apiRoot` (`/api/auth` by default). `@vincentaugerot/chassis-auth/testing` gives the providers of a test, with an `HttpClient` that `HttpTestingController` answers.

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
