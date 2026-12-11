import { HttpTestingController } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { signedInGuard, signedOutGuard } from './guards';
import { Session } from './session';
import { CLAIRE, provideChassisAuthTesting } from './testing';

@Component({ template: 'page' })
class Page {}

describe('guards', () => {
  beforeEach(() =>
    TestBed.configureTestingModule({
      providers: [
        provideChassisAuthTesting(),
        provideRouter([
          { path: 'connexion', component: Page, canActivate: [signedOutGuard] },
          {
            path: '',
            canActivate: [signedInGuard],
            children: [
              { path: '', component: Page },
              { path: 'choses', component: Page },
            ],
          },
        ]),
      ],
    }),
  );

  it('sends a person without a session to the sign-in, with the page to come back to', async () => {
    await RouterTestingHarness.create('/choses?etat=sorti');

    expect(TestBed.inject(Router).url).toBe('/connexion?retour=%2Fchoses%3Fetat%3Dsorti');
  });

  it('never sends to the sign-in a member whose session the API could not read', async () => {
    const session = TestBed.inject(Session);
    const http = TestBed.inject(HttpTestingController);
    const error = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const loading = session.load();
    http.expectOne('/api/auth/me').flush(null, { status: 429, statusText: 'Too Many Requests' });
    await loading;

    const navigating = RouterTestingHarness.create('/choses');
    await vi.waitFor(() =>
      http.expectOne('/api/auth/me').flush(null, { status: 429, statusText: 'Too Many Requests' }),
    );
    await navigating;

    expect(TestBed.inject(Router).url).not.toContain('/connexion');
    error.mockRestore();
  });

  it('reads again a session that could not be read, then lets the member in', async () => {
    const session = TestBed.inject(Session);
    const http = TestBed.inject(HttpTestingController);
    const error = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const loading = session.load();
    http.expectOne('/api/auth/me').flush(null, { status: 503, statusText: 'Service Unavailable' });
    await loading;

    const navigating = RouterTestingHarness.create('/choses');
    await vi.waitFor(() => http.expectOne('/api/auth/me').flush(CLAIRE));
    await navigating;

    expect(TestBed.inject(Router).url).toBe('/choses');
    error.mockRestore();
  });

  it('lets a member in, and sends them home from the sign-in', async () => {
    const session = TestBed.inject(Session);
    const loading = session.load();
    TestBed.inject(HttpTestingController).expectOne('/api/auth/me').flush(CLAIRE);
    await loading;

    const harness = await RouterTestingHarness.create('/choses');
    expect(TestBed.inject(Router).url).toBe('/choses');

    await harness.navigateByUrl('/connexion');
    expect(TestBed.inject(Router).url).toBe('/');
  });
});
