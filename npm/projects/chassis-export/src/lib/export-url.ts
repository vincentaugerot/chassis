import { InjectionToken } from '@angular/core';

/** The filters of a list, as its export reads them from the query string: an empty value, false, null or undefined is left out. */
export type ExportFilters = Readonly<Record<string, string | number | boolean | null | undefined>>;

/** Where chassis-export finds the exports of the API, the same for every application unless it provides its own. */
export interface ChassisExportConfig {
  /** The route of the exports of the API, which serves /{key}. */
  route: string;
}

export const DEFAULT_CHASSIS_EXPORT_CONFIG: ChassisExportConfig = { route: '/api/exports' };

export const CHASSIS_EXPORT_CONFIG = new InjectionToken<ChassisExportConfig>('CHASSIS_EXPORT_CONFIG', {
  providedIn: 'root',
  factory: () => DEFAULT_CHASSIS_EXPORT_CONFIG,
});

/** The address of the export of the key with the filters of its list, such as /api/exports/customers?search=dupont&archived=true. */
export function exportUrl(
  key: string,
  filters: ExportFilters = {},
  route = DEFAULT_CHASSIS_EXPORT_CONFIG.route,
): string {
  const query = new URLSearchParams();
  for (const [name, value] of Object.entries(filters)) {
    if (value === null || value === undefined || value === false || value === '') continue;
    query.append(name, String(value));
  }
  const search = query.toString();
  return `${route}/${encodeURIComponent(key)}${search ? `?${search}` : ''}`;
}
