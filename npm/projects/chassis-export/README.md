# @vincentaugerot/chassis-export

The link that downloads the CSV export of a list, with the filters of the list as they are now. The browser downloads the file under the name that the API gives it, as it comes, without holding it in memory; the link keeps the look that the application gives it.

```html
<a class="button" chassisExport="customers" [chassisExportFilters]="{ search, archived }">Exporter</a>
<!-- href: /api/exports/customers?search=dupont&archived=true -->
```

The exports are served under `/api/exports/{key}` by default; an application serves them elsewhere by providing `CHASSIS_EXPORT_CONFIG`. `exportUrl(key, filters)` gives the same address outside a template.

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
