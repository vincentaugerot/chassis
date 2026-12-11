import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { EnvironmentProviders, Provider } from '@angular/core';
import { CHASSIS_AUTH_CONFIG, ChassisAuthConfig } from './config';
import { CurrentUser } from './current-user';
import { sessionInterceptor } from './session-interceptor';

/** The providers of chassis-auth for a test: its configuration and an HttpClient that HttpTestingController answers. */
export function provideChassisAuthTesting(
  config: Partial<ChassisAuthConfig> = {},
): (Provider | EnvironmentProviders)[] {
  return [
    {
      provide: CHASSIS_AUTH_CONFIG,
      useValue: {
        appName: 'Lefebvre Location',
        apiRoot: '/api/auth',
        signIn: { route: '/connexion' },
        home: '/',
        otherApplications: ['/admin/'],
        switchTo: null,
        ...config,
      } satisfies ChassisAuthConfig,
    },
    provideHttpClient(withInterceptors([sessionInterceptor])),
    provideHttpClientTesting(),
  ];
}

export const CLAIRE: CurrentUser = {
  id: '0193d0c4-0000-7000-8000-000000000001',
  name: 'Claire Lefebvre',
  email: 'claire@lefebvre.test',
  role: 'manager',
  canOpenAdmin: true,
};

/** Lets the promises that an answer of HttpTestingController resolves run, then renders the page again. */
export async function settle(fixture: {
  whenStable(): Promise<unknown>;
  detectChanges(): void;
}): Promise<void> {
  for (let round = 0; round < 3; round++) {
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
  }
  fixture.detectChanges();
}
