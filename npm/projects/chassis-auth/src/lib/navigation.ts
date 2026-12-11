import { Injectable, inject } from '@angular/core';
import { Router, UrlTree } from '@angular/router';
import { CHASSIS_AUTH_CONFIG, RETURN_PARAMETER } from './config';

/** The moves between the pages of the applications and their sign-in. */
@Injectable({ providedIn: 'root' })
export class AuthNavigation {
  private readonly router = inject(Router);
  private readonly config = inject(CHASSIS_AUTH_CONFIG);

  /**
   * Where a person without a session goes, then comes back to `returnUrl` once signed in: a UrlTree of this application, or null
   * once the browser leaves for the sign-in of another application.
   */
  signInFor(returnUrl: string): UrlTree | null {
    const signIn = this.config.signIn;
    if ('route' in signIn)
      return this.router.createUrlTree([signIn.route], {
        queryParams: { [RETURN_PARAMETER]: returnUrl },
      });
    const page = new URL(signIn.href, window.location.origin);
    page.searchParams.set(RETURN_PARAMETER, this.absolute(returnUrl));
    window.location.assign(page.pathname + page.search);
    return null;
  }

  /** Opens the sign-in, without a page to come back to, such as once signed out. */
  async toSignIn(): Promise<void> {
    const signIn = this.config.signIn;
    if ('route' in signIn) await this.router.navigateByUrl(signIn.route);
    else window.location.assign(signIn.href);
  }

  /** Opens the page that sent a person to the sign-in, or the home of the application. */
  async returnTo(returnUrl: string | null | undefined): Promise<void> {
    const target =
      returnUrl && returnUrl.startsWith('/') && !returnUrl.startsWith('//')
        ? returnUrl
        : this.config.home;
    if (
      this.config.otherApplications.some(
        (base) => target === base.replace(/\/$/, '') || target.startsWith(base),
      )
    ) {
      window.location.assign(target);
      return;
    }
    await this.router.navigateByUrl(target);
  }

  // An address of this application from the root of the origin, as another application reads it: /admin/equipe for /equipe.
  private absolute(url: string): string {
    const base = document.querySelector('base')?.getAttribute('href') ?? '/';
    return base.replace(/\/$/, '') + url;
  }
}
