import { ComponentFixture, TestBed } from '@angular/core/testing';
import { fileUrl, thumbnailUrl } from './config';
import { ChassisPhoto } from './photo';

describe('ChassisPhoto', () => {
  let fixture: ComponentFixture<ChassisPhoto>;

  beforeEach(() => {
    fixture = TestBed.createComponent(ChassisPhoto);
    fixture.componentRef.setInput('fileId', '0193a6c2-7b1e-7c3d-9f00-5e1b2c3d4e5f');
    fixture.componentRef.setInput('alt', 'Nacelle 12 m, vue de face');
    fixture.detectChanges();
  });

  function images(): HTMLImageElement[] {
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll('img')];
  }

  it('shows the thumbnail, and loads the photo only once opened', () => {
    expect(images().map((image) => image.getAttribute('src'))).toEqual(['/api/files/0193a6c2-7b1e-7c3d-9f00-5e1b2c3d4e5f/thumbnail']);
    expect(images()[0].alt).toBe('Nacelle 12 m, vue de face');

    (fixture.nativeElement.querySelector('button') as HTMLButtonElement).click();
    fixture.detectChanges();

    expect(images().map((image) => image.getAttribute('src'))).toEqual([
      '/api/files/0193a6c2-7b1e-7c3d-9f00-5e1b2c3d4e5f/thumbnail',
      '/api/files/0193a6c2-7b1e-7c3d-9f00-5e1b2c3d4e5f',
    ]);
    expect((fixture.nativeElement.querySelector('dialog') as HTMLDialogElement).hasAttribute('open')).toBe(true);
  });

  it('closes the photo', () => {
    (fixture.nativeElement.querySelector('button') as HTMLButtonElement).click();
    fixture.detectChanges();

    fixture.componentInstance.close();

    expect((fixture.nativeElement.querySelector('dialog') as HTMLDialogElement).hasAttribute('open')).toBe(false);
  });
});

describe('the addresses of the files', () => {
  it('escapes the identifier', () => {
    expect(fileUrl('a/b')).toBe('/api/files/a%2Fb');
    expect(thumbnailUrl('f1', '/files')).toBe('/files/f1/thumbnail');
  });
});
