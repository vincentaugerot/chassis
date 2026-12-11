import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CHASSIS_FILES_CONFIG, DEFAULT_CHASSIS_FILES_CONFIG } from './config';
import { ReducedPhoto } from './photo-reduction';
import { PhotoUploader } from './photo-uploader';

const PHOTO: ReducedPhoto = { blob: new Blob(['webp'], { type: 'image/webp' }), width: 1600, height: 1200, type: 'image/webp' };
const URL = '/api/exemple/choses/42/photos';

describe('PhotoUploader', () => {
  let uploader: PhotoUploader;
  let http: HttpTestingController;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: CHASSIS_FILES_CONFIG, useValue: { ...DEFAULT_CHASSIS_FILES_CONFIG, retries: 3, retryDelay: 1000 } },
      ],
    });
    uploader = TestBed.inject(PhotoUploader);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
  });

  it('sends the photo in multipart/form-data under its field', () => {
    let answer: unknown;
    uploader.upload(URL, PHOTO, 'photo').subscribe((response) => (answer = response));

    const request = http.expectOne(URL);
    expect(request.request.method).toBe('POST');
    const body = request.request.body as FormData;
    const file = body.get('photo') as File;
    expect(file.type).toBe('image/webp');
    expect(file.name).toBe('photo.webp');
    request.flush({ id: 'f1' });

    expect(answer).toEqual({ id: 'f1' });
  });

  it('attempts again after a failure of the network or of the server, each wait doubled', async () => {
    const attempts: number[] = [];
    let answer: unknown;
    uploader.upload(URL, PHOTO, 'file', (attempt) => attempts.push(attempt)).subscribe((response) => (answer = response));

    http.expectOne(URL).error(new ProgressEvent('error'));
    await vi.advanceTimersByTimeAsync(999);
    http.expectNone(URL);
    await vi.advanceTimersByTimeAsync(1);
    http.expectOne(URL).flush(null, { status: 503, statusText: 'Service Unavailable' });
    await vi.advanceTimersByTimeAsync(2000);
    http.expectOne(URL).flush({ id: 'f2' });

    expect(attempts).toEqual([1, 2]);
    expect(answer).toEqual({ id: 'f2' });
  });

  it('gives up after its last attempt', async () => {
    let failed: unknown;
    uploader.upload(URL, PHOTO).subscribe({ error: (error) => (failed = error) });

    http.expectOne(URL).flush(null, { status: 502, statusText: 'Bad Gateway' });
    for (const wait of [1000, 2000, 4000]) {
      await vi.advanceTimersByTimeAsync(wait);
      http.expectOne(URL).flush(null, { status: 502, statusText: 'Bad Gateway' });
    }

    expect(failed).toBeDefined();
    await vi.advanceTimersByTimeAsync(60_000);
    http.expectNone(URL);
  });

  it('never attempts again a photo that the server refuses', async () => {
    let failed: unknown;
    uploader.upload(URL, PHOTO).subscribe({ error: (error) => (failed = error) });

    http.expectOne(URL).flush({ errors: { file: ['La photo pèse 15 Mo au plus.'] } }, { status: 400, statusText: 'Bad Request' });
    await vi.advanceTimersByTimeAsync(60_000);

    http.expectNone(URL);
    expect(failed).toBeDefined();
  });
});
