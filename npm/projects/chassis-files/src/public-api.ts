/*
 * The public API of chassis-files: the photos of the applications built on Chassis. A photo is reduced and
 * compressed in the browser, then sent to the endpoint of the module that owns it, with a new attempt when the network fails; the API
 * serves it and its thumbnail under /api/files, behind the rights of that module. No call of the client of the API of an application:
 * the routes of the files are part of the contract of Chassis.
 */

export * from './lib/config';
export * from './lib/photo-reduction';
export * from './lib/photo-uploader';
export * from './lib/photo-upload';
export * from './lib/photo';
