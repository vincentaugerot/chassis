import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CHASSIS_FILES_CONFIG, DEFAULT_CHASSIS_FILES_CONFIG } from './config';
import { PHOTO_CODEC, PhotoCodec } from './photo-reduction';
import { ChassisPhotoUpload } from './photo-upload';

const URL = '/api/exemple/choses/42/photos';

/** A codec without canvas: every photo of 4000 x 3000 pixels, encoded as the type asked. */
const codec: PhotoCodec = {
  decode: async () => ({ width: 4000, height: 3000, source: {} as CanvasImageSource, close: () => undefined }),
  encode: async (_image, width, height, type) => new Blob([`${width}x${height}`], { type }),
};

describe('ChassisPhotoUpload', () => {
  let fixture: ComponentFixture<ChassisPhotoUpload>;
  let http: HttpTestingController;
  let uploaded: unknown[];

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: PHOTO_CODEC, useValue: codec },
        { provide: CHASSIS_FILES_CONFIG, useValue: { ...DEFAULT_CHASSIS_FILES_CONFIG, retries: 2, retryDelay: 1000 } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ChassisPhotoUpload);
    fixture.componentRef.setInput('url', URL);
    uploaded = [];
    fixture.componentInstance.uploaded.subscribe((response) => uploaded.push(response));
    fixture.detectChanges();
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
  });

  async function choosePhoto(): Promise<void> {
    const input = fixture.nativeElement.querySelector('[data-testid="photo-input"]') as HTMLInputElement;
    Object.defineProperty(input, 'files', { value: [new File(['jpeg'], 'IMG_0001.HEIC', { type: 'image/heic' })], configurable: true });
    await fixture.componentInstance.choose({ target: input } as unknown as Event);
    fixture.detectChanges();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  it('sends the photo reduced to 1600 pixels, then gives what the endpoint answered', async () => {
    await choosePhoto();

    const request = http.expectOne(URL);
    const file = (request.request.body as FormData).get('file') as File;
    expect(file.type).toBe('image/webp');
    expect(await file.text()).toBe('1600x1200');
    expect(text()).toContain('Envoi de la photo');
    request.flush({ id: 'f1' });
    fixture.detectChanges();

    expect(uploaded).toEqual([{ id: 'f1' }]);
    expect(fixture.componentInstance.state()).toBe('idle');
  });

  it('attempts again by itself when the network fails, and says so', async () => {
    await choosePhoto();

    http.expectOne(URL).error(new ProgressEvent('error'));
    fixture.detectChanges();
    expect(text()).toContain("Nouvel essai d'envoi (1 sur 2)");
    await vi.advanceTimersByTimeAsync(1000);
    http.expectOne(URL).flush({ id: 'f2' });

    expect(uploaded).toEqual([{ id: 'f2' }]);
  });

  it('offers « Réessayer » once every attempt failed, and sends the same photo again', async () => {
    await choosePhoto();
    http.expectOne(URL).error(new ProgressEvent('error'));
    await vi.advanceTimersByTimeAsync(1000);
    http.expectOne(URL).error(new ProgressEvent('error'));
    await vi.advanceTimersByTimeAsync(2000);
    http.expectOne(URL).error(new ProgressEvent('error'));
    fixture.detectChanges();

    expect(text()).toContain("L'envoi de la photo a échoué");
    const again = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((button) => button.textContent?.includes('Réessayer'));
    expect(again).toBeDefined();
    again!.click();
    const request = http.expectOne(URL);
    expect(await ((request.request.body as FormData).get('file') as File).text()).toBe('1600x1200');
    request.flush({ id: 'f3' });

    expect(uploaded).toEqual([{ id: 'f3' }]);
  });

  it('shows the refusal of the server under the button, without new attempt', async () => {
    await choosePhoto();

    http.expectOne(URL).flush(
      { errors: { file: ['La photo doit être une image JPEG, PNG ou WebP.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    fixture.detectChanges();

    expect(text()).toContain('La photo doit être une image JPEG, PNG ou WebP.');
    expect(text()).not.toContain('Réessayer');
    expect(uploaded).toEqual([]);
  });
});
