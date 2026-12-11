import { HttpClient, HttpContext, HttpContextToken, HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CHASSIS_AUTH_CONFIG } from './config';
import { CurrentUser, Invitation } from './current-user';

/**
 * Marks a request whose page says itself that a limit of the API refused it (429), such as the sign-in: an interceptor that tells the
 * person about the limit, such as a toast of the application, leaves it alone.
 */
export const SAYS_ITS_OWN_LIMIT = new HttpContextToken<boolean>(() => false);

/** The context of a request whose page says itself that a limit of the API refused it. */
export function sayingItsOwnLimit(): HttpContext {
  return new HttpContext().set(SAYS_ITS_OWN_LIMIT, true);
}

/** Why a sign-in did not open a session. */
export type SignInFailure = 'refused' | 'too-many-attempts';

/** What became of a new password chosen on the page of a reset link. */
export type PasswordResetResult =
  /** The password changed: the person signs in with it. */
  | 'done'
  /** The link has expired, was already used or never existed. */
  | 'closed'
  /** The API refused the password, such as the e-mail of the account. */
  | 'refused'
  | 'too-many-attempts';

/** What became of a new password chosen by the member of the session. */
export type PasswordChangeResult =
  /** The password changed: this session goes on, the others end within a minute. */
  | 'done'
  /** The current password given is not that of the account. */
  | 'wrong-current-password'
  /** The API refused the new password, such as the e-mail of the account. */
  | 'refused'
  | 'too-many-attempts';

/**
 * The session of the browser, kept by the API in its cookie: no token in the browser. The application reads it when it starts
 * (provideChassisAuth), then follows it here.
 */
@Injectable({ providedIn: 'root' })
export class Session {
  private readonly http = inject(HttpClient);
  private readonly config = inject(CHASSIS_AUTH_CONFIG);
  private readonly user = signal<CurrentUser | null>(null);
  private readonly unread = signal(false);

  /** The member of the session, or null without a session. */
  readonly currentUser = this.user.asReadonly();
  readonly signedIn = computed(() => this.user() !== null);

  /**
   * Whether the last reading of the session failed for another reason than the absence of a session: a limit of the API (429), an
   * error of the server or of the network. The member known before, if any, stays.
   */
  readonly unreadable = this.unread.asReadonly();

  /**
   * Reads the member of the session from the API: null without a session (401). When the session cannot be read, such as on a 429, a
   * 5xx or without network, it keeps the member known before, so that a limit of the API never signs anyone out, and says so in
   * unreadable.
   */
  async load(): Promise<CurrentUser | null> {
    try {
      this.user.set(await firstValueFrom(this.http.get<CurrentUser>(`${this.config.apiRoot}/me`)));
      this.unread.set(false);
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        this.user.set(null);
        this.unread.set(false);
      } else {
        console.error('The session could not be read.', error);
        this.unread.set(true);
      }
    }
    return this.user();
  }

  /** Signs in with an e-mail and a password: null once signed in, otherwise why not. Throws for any other error. */
  async signIn(
    email: string,
    password: string,
    rememberMe: boolean,
  ): Promise<SignInFailure | null> {
    try {
      await firstValueFrom(
        this.http.post(
          `${this.config.apiRoot}/login`,
          { email, password, rememberMe },
          { context: sayingItsOwnLimit() },
        ),
      );
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401) return 'refused';
      if (error instanceof HttpErrorResponse && error.status === 429) return 'too-many-attempts';
      throw error;
    }
    await this.load();
    return null;
  }

  /** Ends the session of this browser. A session already ended is no error. */
  async signOut(): Promise<void> {
    try {
      await firstValueFrom(this.http.post(`${this.config.apiRoot}/logout`, null));
    } catch (error) {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) throw error;
    }
    this.user.set(null);
    this.unread.set(false);
  }

  /** Forgets the session that the API no longer knows, such as after a 401. */
  forget(): void {
    this.user.set(null);
    this.unread.set(false);
  }

  /** The invitation of a link, or null when it has expired, was already used or never existed. */
  async readInvitation(token: string): Promise<Invitation | null> {
    try {
      return await firstValueFrom(
        this.http.get<Invitation>(`${this.config.apiRoot}/invitation`, { params: { token } }),
      );
    } catch (error) {
      if (error instanceof HttpErrorResponse && (error.status === 404 || error.status === 400))
        return null;
      throw error;
    }
  }

  /**
   * Accepts an invitation with the password that the guest chose, which signs them in: false when the link no longer works.
   * The page checks the rules of the password before.
   */
  async acceptInvitation(token: string, password: string, rememberMe: boolean): Promise<boolean> {
    try {
      await firstValueFrom(
        this.http.post(`${this.config.apiRoot}/invitation/accept`, { token, password, rememberMe }),
      );
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 400) return false;
      throw error;
    }
    await this.load();
    return true;
  }

  /**
   * Asks for the link that resets the password of this e-mail. The API answers the same for any address, an unknown one included:
   * 'sent' says only that the request was taken, 'too-many-attempts' that the limit of the sign-in refused it.
   */
  async requestPasswordReset(email: string): Promise<'sent' | 'too-many-attempts'> {
    try {
      await firstValueFrom(
        this.http.post(
          `${this.config.apiRoot}/password/forgot`,
          { email },
          { context: sayingItsOwnLimit() },
        ),
      );
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 429) return 'too-many-attempts';
      throw error;
    }
    return 'sent';
  }

  /**
   * Chooses a new password with the token of a reset link, without opening a session: the person signs in afterwards. The page
   * checks the rules of the password before. Throws for any other error.
   */
  async resetPassword(token: string, password: string): Promise<PasswordResetResult> {
    try {
      await firstValueFrom(
        this.http.post(
          `${this.config.apiRoot}/password/reset`,
          { token, password },
          { context: sayingItsOwnLimit() },
        ),
      );
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 404) return 'closed';
      if (error instanceof HttpErrorResponse && error.status === 400) return 'refused';
      if (error instanceof HttpErrorResponse && error.status === 429) return 'too-many-attempts';
      throw error;
    }
    return 'done';
  }

  /**
   * Changes the password of the member of the session, with their current one. The API writes the cookie of this session again, so
   * it goes on. The page checks the rules of the new password before. Throws for any other error.
   */
  async changePassword(
    currentPassword: string,
    newPassword: string,
  ): Promise<PasswordChangeResult> {
    try {
      await firstValueFrom(
        this.http.post(
          `${this.config.apiRoot}/password/change`,
          { currentPassword, newPassword },
          { context: sayingItsOwnLimit() },
        ),
      );
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 400)
        return isProblemOf(error, 'currentPassword') ? 'wrong-current-password' : 'refused';
      if (error instanceof HttpErrorResponse && error.status === 429) return 'too-many-attempts';
      throw error;
    }
    return 'done';
  }
}

/** Whether the validation problem of a 400 names this field among its errors. */
function isProblemOf(error: HttpErrorResponse, field: string): boolean {
  const errors: unknown = (error.error as { errors?: unknown } | null)?.errors;
  return typeof errors === 'object' && errors !== null && field in errors;
}
