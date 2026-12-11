import { Directive, computed, inject, input } from '@angular/core';
import { CHASSIS_EXPORT_CONFIG, ExportFilters, exportUrl } from './export-url';

/**
 * The link « Exporter » of a list: it downloads the CSV of the export of its key with the filters of the list
 * as they are now, such as `<a hlmBtn variant="outline" chassisExport="customers" [chassisExportFilters]="{ search, archived }">`.
 * The look stays that of the application, which styles the link as a button; the browser downloads the file under the dated name that
 * the API gives it, as it comes, without holding it in memory. The application shows the link only to who may export, as the policy
 * of the export says (403 otherwise).
 */
@Directive({
  selector: 'a[chassisExport]',
  host: {
    '[attr.href]': 'href()',
    download: '',
    rel: 'nofollow',
  },
})
export class ChassisExportLink {
  private readonly config = inject(CHASSIS_EXPORT_CONFIG);

  /** The key of the export, as its module declares it, such as customers. */
  readonly key = input.required<string>({ alias: 'chassisExport' });
  /** The filters of the list, as its query string holds them. */
  readonly chassisExportFilters = input<ExportFilters>({});

  readonly href = computed(() => exportUrl(this.key(), this.chassisExportFilters(), this.config.route));
}
