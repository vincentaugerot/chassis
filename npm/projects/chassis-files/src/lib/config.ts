import { InjectionToken } from '@angular/core';

/** What chassis-files does with a photo, the same for every application unless it provides its own. */
export interface ChassisFilesConfig {
  /** The route of the files of the API, which serves /{id} and /{id}/thumbnail. */
  route: string;
  /** The longest side of a photo sent, in pixels. */
  maxSide: number;
  /** The quality of its WebP, or of its JPEG when the browser does not encode WebP, from 0 to 1. */
  quality: number;
  /** The new attempts after a failed sending, from the network or the server, never after a refusal of the photo (4xx). */
  retries: number;
  /** The wait before the first new attempt, in milliseconds, doubled at each one. */
  retryDelay: number;
}

export const DEFAULT_CHASSIS_FILES_CONFIG: ChassisFilesConfig = {
  route: '/api/files',
  maxSide: 1600,
  quality: 0.8,
  retries: 3,
  retryDelay: 1000,
};

export const CHASSIS_FILES_CONFIG = new InjectionToken<ChassisFilesConfig>('CHASSIS_FILES_CONFIG', {
  providedIn: 'root',
  factory: () => DEFAULT_CHASSIS_FILES_CONFIG,
});

/** The address of the content of a file. */
export function fileUrl(id: string, route = DEFAULT_CHASSIS_FILES_CONFIG.route): string {
  return `${route}/${encodeURIComponent(id)}`;
}

/** The address of the thumbnail of a photo, 320 pixels on its longest side. */
export function thumbnailUrl(id: string, route = DEFAULT_CHASSIS_FILES_CONFIG.route): string {
  return `${fileUrl(id, route)}/thumbnail`;
}
