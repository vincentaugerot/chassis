import { exportUrl } from './export-url';

describe('exportUrl', () => {
  it('names the export of the key under the route of the exports', () => {
    expect(exportUrl('choses')).toBe('/api/exports/choses');
  });

  it('carries each filter given, and leaves out those empty, false or absent', () => {
    expect(
      exportUrl('choses', { search: 'dupont lyon', type: '', archived: true, page: undefined, kind: null, open: false }),
    ).toBe('/api/exports/choses?search=dupont+lyon&archived=true');
  });

  it('encodes the key and the values', () => {
    expect(exportUrl('a/b', { search: 'l\'atelier & co' }, '/api/v2/exports')).toBe(
      '/api/v2/exports/a%2Fb?search=l%27atelier+%26+co',
    );
  });
});
