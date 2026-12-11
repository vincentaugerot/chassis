import { readMonitoringSettings } from './monitoring';

describe('readMonitoringSettings', () => {
  function page(content: string | null): Document {
    const document = new DOMParser().parseFromString('<html><head></head></html>', 'text/html');
    if (content !== null) {
      const meta = document.createElement('meta');
      meta.name = 'sentry';
      meta.content = content;
      document.head.append(meta);
    }
    return document;
  }

  it('reads the settings that the API writes in the page', () => {
    const settings = readMonitoringSettings(
      page(
        '{"dsn":"https://key@o1.ingest.de.sentry.io/42","environment":"production","release":"abc","tunnel":"/api/monitoring/tunnel"}',
      ),
    );

    expect(settings).toEqual({
      dsn: 'https://key@o1.ingest.de.sentry.io/42',
      environment: 'production',
      release: 'abc',
      tunnel: '/api/monitoring/tunnel',
    });
  });

  it('gives nothing without a DSN, with the placeholder of ng serve, or with unreadable settings', () => {
    expect(readMonitoringSettings(page(null))).toBeNull();
    expect(readMonitoringSettings(page(''))).toBeNull();
    expect(readMonitoringSettings(page('__SENTRY__'))).toBeNull();
    expect(readMonitoringSettings(page('{"dsn":""}'))).toBeNull();
    expect(readMonitoringSettings(page('{not json'))).toBeNull();
  });
});
