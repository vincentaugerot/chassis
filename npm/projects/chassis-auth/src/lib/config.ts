import { InjectionToken } from '@angular/core';

/** Where a person without a session signs in. */
export type SignInPage =
  /** A route of this application, such as /connexion in the back office, which mounts the pages of chassis-auth. */
  | { readonly route: string }
  /** The address of the page of another application of the same origin, such as /connexion from the admin. */
  | { readonly href: string };

/** The other application of the same origin, which the menu of the account opens with a full page load. */
export interface ApplicationLink {
  readonly label: string;
  /** The SVG of its icon, such as one of @ng-icons/lucide: chassis-auth draws nothing itself. */
  readonly icon: string;
  readonly href: string;
  /** Shown only to a member whose role opens the admin (CurrentUser.canOpenAdmin). */
  readonly adminOnly: boolean;
}

export interface ChassisAuthConfig {
  /** The name of the application, at the top of the pages of the sign-in. */
  readonly appName: string;
  /** The root of the endpoints of the session on the API. */
  readonly apiRoot: string;
  /** Where a person without a session signs in. */
  readonly signIn: SignInPage;
  /** Where a person goes once signed in, when no page sent them to the sign-in. */
  readonly home: string;
  /**
   * The base addresses of the other applications of the same origin, such as /admin/: a page of one of them, that sent a person to
   * the sign-in, is opened again by the browser once they are signed in, outside the router of this application.
   */
  readonly otherApplications: readonly string[];
  /** The other application that the menu of the account opens, such as the admin from the back office, or none. */
  readonly switchTo: ApplicationLink | null;
}

export const CHASSIS_AUTH_CONFIG = new InjectionToken<ChassisAuthConfig>('CHASSIS_AUTH_CONFIG');

/** The query parameter that carries the page to return to once signed in. */
export const RETURN_PARAMETER = 'retour';

/** The query parameter that carries the secret of an invitation link. */
export const INVITATION_TOKEN_PARAMETER = 'jeton';

/** The query parameter that carries the secret of a link that resets a password. */
export const PASSWORD_RESET_TOKEN_PARAMETER = 'jeton';

/** The rules of a password that the API applies. */
export const PASSWORD_MIN_LENGTH = 12;
export const PASSWORD_MAX_LENGTH = 256;
