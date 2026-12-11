# @vincentaugerot/chassis-monitoring

Sentry for an Angular application built with `@vincentaugerot/chassis-auth`. The API writes the settings of the browser SDK in the meta `sentry` of the page; without them, as in development, nothing starts. Once started: the errors of the application, the traces of 10 % of the navigations, kept on the origin of the application, the name of the application as a tag, and the identifier of the member alone, no other personal data.

```ts
// main.ts
import { startMonitoring } from '@vincentaugerot/chassis-monitoring';

startMonitoring('back-office');
bootstrapApplication(App, appConfig);

// app.config.ts
import { provideMonitoring } from '@vincentaugerot/chassis-monitoring';

export const appConfig: ApplicationConfig = {
  providers: [provideMonitoring() /* , provideChassisAuth(...) */],
};
```

```html
<meta name="sentry" content='{"dsn":"https://key@o0.ingest.sentry.io/0","environment":"production","tunnel":"/api/monitoring"}' />
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
