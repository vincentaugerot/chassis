import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { CHASSIS_AUTH_CONFIG } from './config';
import { AuthNavigation } from './navigation';
import { Session } from './session';

/**
 * The pages of a member: a person without a session goes to the sign-in, then comes back to the page they asked for. A session that
 * could not be read, such as on a limit of the API (429), is read again once: if it still cannot be, the navigation stops where it is,
 * never on the sign-in, and the person tries again once the application has said why.
 */
export const signedInGuard: CanActivateFn = async (_route, state) => {
  const session = inject(Session);
  const navigation = inject(AuthNavigation);
  if (session.signedIn()) return true;
  if (session.unreadable()) {
    await session.load();
    if (session.signedIn()) return true;
    if (session.unreadable()) return false;
  }
  return navigation.signInFor(state.url) ?? false;
};

/** The pages of the sign-in: a member already signed in goes to the home of the application. */
export const signedOutGuard: CanActivateFn = () =>
  !inject(Session).signedIn() || inject(Router).parseUrl(inject(CHASSIS_AUTH_CONFIG).home);
