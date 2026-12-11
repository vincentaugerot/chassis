/*
 * The public API of chassis-export: the CSV exports of the lists of the applications built on Chassis. A link
 * downloads the export of a key with the filters of its list; the API writes the file, dated, for Excel in French, behind the policy
 * that the module of the export declared. No call of the client of the API of an application: the route of the exports is part of the
 * contract of Chassis.
 */

export * from './lib/export-url';
export * from './lib/export-link';
