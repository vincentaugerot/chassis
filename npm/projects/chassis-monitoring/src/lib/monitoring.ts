import {
  EnvironmentProviders,
  ErrorHandler,
  effect,
  inject,
  makeEnvironmentProviders,
  provideAppInitializer,
} from '@angular/core';
import * as Sentry from '@sentry/angular';
import { Session } from '@vincentaugerot/chassis-auth';

/** The settings of the Sentry SDK of the browser, which the API writes in the meta sentry of each page. */
export interface MonitoringSettings {
  readonly dsn: string;
  readonly environment?: string | null;
  readonly release?: string | null;
  /** The address of the tunnel of the API, on the same origin, through which the events go. */
  readonly tunnel?: string | null;
}

/**
 * The settings of the meta sentry of the page, or null while the API gives none: no DSN, as in development, or a page that the API
 * did not serve, such as that of ng serve, where the placeholder stays.
 */
export function readMonitoringSettings(document: Document): MonitoringSettings | null {
  const content = document.querySelector<HTMLMetaElement>('meta[name="sentry"]')?.content ?? '';
  if (!content.startsWith('{')) return null;
  try {
    const settings = JSON.parse(content) as Partial<MonitoringSettings>;
    return typeof settings.dsn === 'string' && settings.dsn !== ''
      ? (settings as MonitoringSettings)
      : null;
  } catch {
    return null;
  }
}

/**
 * Starts Sentry before the application, tagged with its name: the errors, and traces of 10 % of the
 * navigations. No personal data: the browser SDK sends none by default since its version 11 (no IP address, no cookie), and
 * provideMonitoring joins the identifier of the member alone. Does nothing without settings.
 */
export function startMonitoring(app: string, settings = readMonitoringSettings(document)): boolean {
  if (!settings) return false;
  Sentry.init({
    dsn: settings.dsn,
    environment: settings.environment ?? undefined,
    release: settings.release ?? undefined,
    tunnel: settings.tunnel ?? undefined,
    integrations: [Sentry.browserTracingIntegration()],
    tracesSampleRate: 0.1,
    // The traces stay on the origin of the application: no header of Sentry towards another server.
    tracePropagationTargets: [/^\/(?!\/)/],
    initialScope: { tags: { app } },
  });
  return true;
}

/** Sends the errors of the application to Sentry, traces its navigations and joins the identifier of the member to its events. */
export function provideMonitoring(): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: ErrorHandler, useValue: Sentry.createErrorHandler() },
    provideAppInitializer(() => {
      inject(Sentry.TraceService);
      const session = inject(Session);
      effect(() => {
        const user = session.currentUser();
        Sentry.setUser(user ? { id: user.id } : null);
      });
    }),
  ]);
}
