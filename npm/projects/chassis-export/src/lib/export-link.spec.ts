import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { CHASSIS_EXPORT_CONFIG } from './export-url';
import { ChassisExportLink } from './export-link';

@Component({
  imports: [ChassisExportLink],
  template: `<a chassisExport="choses" [chassisExportFilters]="filters()">Exporter</a>`,
})
class Host {
  readonly filters = signal<Record<string, string | boolean | undefined>>({});
}

describe('ChassisExportLink', () => {
  function render() {
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const link = fixture.nativeElement.querySelector('a') as HTMLAnchorElement;
    return { fixture, link };
  }

  it('downloads the export of its key', () => {
    const { link } = render();

    expect(link.getAttribute('href')).toBe('/api/exports/choses');
    expect(link.hasAttribute('download')).toBe(true);
    expect(link.textContent).toBe('Exporter');
  });

  it('follows the filters of the list as they change', () => {
    const { fixture, link } = render();

    fixture.componentInstance.filters.set({ search: 'dupont', archived: true, type: undefined });
    fixture.detectChanges();

    expect(link.getAttribute('href')).toBe('/api/exports/choses?search=dupont&archived=true');
  });

  it('reads the route of the exports that the application provides', () => {
    TestBed.configureTestingModule({ providers: [{ provide: CHASSIS_EXPORT_CONFIG, useValue: { route: '/exports' } }] });

    const { link } = render();

    expect(link.getAttribute('href')).toBe('/exports/choses');
  });
});
