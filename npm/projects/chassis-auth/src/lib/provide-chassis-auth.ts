import {
  EnvironmentProviders,
  inject,
  makeEnvironmentProviders,
  provideAppInitializer,
} from '@angular/core';
import { CHASSIS_AUTH_CONFIG, ChassisAuthConfig } from './config';
import { Session } from './session';

/**
 * The session of an application built on Chassis: read from the API before the first page, so that the guards know it. The
 * application adds sessionInterceptor to its HttpClient: provideHttpClient(withInterceptors([sessionInterceptor])).
 */
export function provideChassisAuth(
  config: Partial<ChassisAuthConfig> & Pick<ChassisAuthConfig, 'appName' | 'signIn'>,
): EnvironmentProviders {
  return makeEnvironmentProviders([
    {
      provide: CHASSIS_AUTH_CONFIG,
      useValue: {
        apiRoot: '/api/auth',
        home: '/',
        otherApplications: [],
        switchTo: null,
        ...config,
      } satisfies ChassisAuthConfig,
    },
    provideAppInitializer(async () => {
      await inject(Session).load();
    }),
  ]);
}
