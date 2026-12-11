import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SAYS_ITS_OWN_LIMIT, Session } from './session';
import { CLAIRE, provideChassisAuthTesting } from './testing';

describe('Session', () => {
  let session: Session;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: provideChassisAuthTesting() });
    session = TestBed.inject(Session);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the member of the session', async () => {
    const loading = session.load();
    http.expectOne('/api/auth/me').flush(CLAIRE);

    expect(await loading).toEqual(CLAIRE);
    expect(session.signedIn()).toBe(true);
  });

  it('has no member without a session', async () => {
    const loading = session.load();
    http.expectOne('/api/auth/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(await loading).toBeNull();
    expect(session.currentUser()).toBeNull();
  });

  it('keeps the member known when the session cannot be read, such as on a limit of the API', async () => {
    const loading = session.load();
    http.expectOne('/api/auth/me').flush(CLAIRE);
    await loading;
    const error = vi.spyOn(console, 'error').mockImplementation(() => undefined);

    for (const status of [429, 503, 0]) {
      const reading = session.load();
      http.expectOne('/api/auth/me').flush(null, { status, statusText: 'Error' });

      expect(await reading).toEqual(CLAIRE);
      expect(session.signedIn()).toBe(true);
      expect(session.unreadable()).toBe(true);
    }
    expect(error).toHaveBeenCalledTimes(3);
    error.mockRestore();

    const readAgain = session.load();
    http.expectOne('/api/auth/me').flush(CLAIRE);
    await readAgain;
    expect(session.unreadable()).toBe(false);
  });

  it('forgets the member only when the API says that there is no session', async () => {
    const loading = session.load();
    http.expectOne('/api/auth/me').flush(CLAIRE);
    await loading;

    const reading = session.load();
    http.expectOne('/api/auth/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(await reading).toBeNull();
    expect(session.signedIn()).toBe(false);
    expect(session.unreadable()).toBe(false);
  });

  it('marks the requests whose page says the limit of the sign-in itself', async () => {
    const signingIn = session.signIn('claire@lefebvre.test', 'faux', false);
    const login = http.expectOne('/api/auth/login');
    expect(login.request.context.get(SAYS_ITS_OWN_LIMIT)).toBe(true);
    login.flush(null, { status: 401, statusText: 'Unauthorized' });
    await signingIn;

    const loading = session.load();
    const me = http.expectOne('/api/auth/me');
    expect(me.request.context.get(SAYS_ITS_OWN_LIMIT)).toBe(false);
    me.flush(CLAIRE);
    await loading;
  });

  it('signs in, then reads the member', async () => {
    const signingIn = session.signIn('claire@lefebvre.test', 'un mot de passe assez long', true);
    const login = http.expectOne('/api/auth/login');
    expect(login.request.body).toEqual({
      email: 'claire@lefebvre.test',
      password: 'un mot de passe assez long',
      rememberMe: true,
    });
    login.flush(null);
    await Promise.resolve();
    http.expectOne('/api/auth/me').flush(CLAIRE);

    expect(await signingIn).toBeNull();
    expect(session.currentUser()).toEqual(CLAIRE);
  });

  it('says why a sign-in failed', async () => {
    const refused = session.signIn('claire@lefebvre.test', 'faux', false);
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(await refused).toBe('refused');

    const limited = session.signIn('claire@lefebvre.test', 'faux', false);
    http.expectOne('/api/auth/login').flush(null, { status: 429, statusText: 'Too Many Requests' });
    expect(await limited).toBe('too-many-attempts');
    expect(session.signedIn()).toBe(false);
  });

  it('forgets the member once signed out', async () => {
    const loading = session.load();
    http.expectOne('/api/auth/me').flush(CLAIRE);
    await loading;

    const signingOut = session.signOut();
    http
      .expectOne({ method: 'POST', url: '/api/auth/logout' })
      .flush(null, { status: 204, statusText: 'No Content' });
    await signingOut;

    expect(session.signedIn()).toBe(false);
  });

  it('reads an invitation, or nothing for a closed link', async () => {
    const open = session.readInvitation('jeton');
    http
      .expectOne('/api/auth/invitation?token=jeton')
      .flush({ name: 'Paul Comptoir', email: 'paul@lefebvre.test' });
    expect(await open).toEqual({ name: 'Paul Comptoir', email: 'paul@lefebvre.test' });

    const closed = session.readInvitation('jeton');
    http
      .expectOne('/api/auth/invitation?token=jeton')
      .flush(null, { status: 404, statusText: 'Not Found' });
    expect(await closed).toBeNull();
  });

  it('accepts an invitation, or says that its link no longer works', async () => {
    const refused = session.acceptInvitation('jeton', 'une phrase de passe', false);
    http
      .expectOne('/api/auth/invitation/accept')
      .flush({ detail: 'expired' }, { status: 400, statusText: 'Bad Request' });
    expect(await refused).toBe(false);

    const accepted = session.acceptInvitation('jeton', 'une phrase de passe', false);
    http.expectOne('/api/auth/invitation/accept').flush(null);
    await Promise.resolve();
    http.expectOne('/api/auth/me').flush(CLAIRE);
    expect(await accepted).toBe(true);
    expect(session.currentUser()).toEqual(CLAIRE);
  });

  it('asks for a reset link, whatever the address', async () => {
    const sent = session.requestPasswordReset('inconnu@lefebvre.test');
    const forgot = http.expectOne('/api/auth/password/forgot');
    expect(forgot.request.body).toEqual({ email: 'inconnu@lefebvre.test' });
    forgot.flush(null, { status: 202, statusText: 'Accepted' });
    expect(await sent).toBe('sent');

    const limited = session.requestPasswordReset('claire@lefebvre.test');
    http
      .expectOne('/api/auth/password/forgot')
      .flush(null, { status: 429, statusText: 'Too Many Requests' });
    expect(await limited).toBe('too-many-attempts');
  });

  it('resets a password without opening a session, or says why not', async () => {
    const done = session.resetPassword('jeton', 'ma nouvelle phrase de passe');
    const reset = http.expectOne('/api/auth/password/reset');
    expect(reset.request.body).toEqual({ token: 'jeton', password: 'ma nouvelle phrase de passe' });
    reset.flush(null, { status: 204, statusText: 'No Content' });
    expect(await done).toBe('done');
    expect(session.signedIn()).toBe(false);

    const answers = [
      [404, 'closed'],
      [400, 'refused'],
      [429, 'too-many-attempts'],
    ] as const;
    for (const [status, result] of answers) {
      const answered = session.resetPassword('jeton', 'ma nouvelle phrase de passe');
      http.expectOne('/api/auth/password/reset').flush(null, { status, statusText: 'Error' });
      expect(await answered).toBe(result);
    }
  });

  it('changes the password of the session and says why it did not', async () => {
    const done = session.changePassword('mon mot de passe actuel', 'ma nouvelle phrase de passe');
    const change = http.expectOne('/api/auth/password/change');
    expect(change.request.body).toEqual({
      currentPassword: 'mon mot de passe actuel',
      newPassword: 'ma nouvelle phrase de passe',
    });
    change.flush(null);
    expect(await done).toBe('done');

    const answers = [
      [400, { errors: { currentPassword: ['wrong'] } }, 'wrong-current-password'],
      [400, { errors: { newPassword: ['refused'] } }, 'refused'],
      [400, null, 'refused'],
      [429, null, 'too-many-attempts'],
    ] as const;
    for (const [status, body, result] of answers) {
      const answered = session.changePassword(
        'mon mot de passe actuel',
        'ma nouvelle phrase de passe',
      );
      http.expectOne('/api/auth/password/change').flush(body, { status, statusText: 'Error' });
      expect(await answered).toBe(result);
    }
  });
});
