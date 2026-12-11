/** The member behind the session, as GET /api/auth/me gives it. Part of the contract of Chassis with its API. */
export interface CurrentUser {
  readonly id: string;
  readonly name: string;
  readonly email: string;
  /** The key of their role, such as manager or counter. */
  readonly role: string;
  /** Whether their role opens the admin (policy Admin): the manager and the support. */
  readonly canOpenAdmin: boolean;
}

/** The invitation of a link, as GET /api/auth/invitation gives it. */
export interface Invitation {
  readonly name: string;
  readonly email: string;
}
