import { DecodedImage, PhotoCodec, reducedSize, reducePhoto, UnreadablePhotoError } from './photo-reduction';

/** A codec without canvas: an image of the size given, and the encodings that the browser would give for each type. */
function fakeCodec(width: number, height: number, encodesWebp = true) {
  const encoded: { width: number; height: number; type: string; quality: number }[] = [];
  let closed = 0;
  const codec: PhotoCodec = {
    decode: async () => ({ width, height, source: {} as CanvasImageSource, close: () => closed++ }) satisfies DecodedImage,
    encode: async (_image, w, h, type, quality) => {
      encoded.push({ width: w, height: h, type, quality });
      // A browser without an encoder of WebP gives a PNG, as toBlob does.
      return new Blob(['pixels'], { type: type === 'image/webp' && !encodesWebp ? 'image/png' : type });
    },
  };
  return { codec, encoded, closed: () => closed };
}

describe('reducedSize', () => {
  it('reduces the longest side to its maximum, the proportions kept', () => {
    expect(reducedSize(4032, 3024, 1600)).toEqual({ width: 1600, height: 1200 });
    expect(reducedSize(3024, 4032, 1600)).toEqual({ width: 1200, height: 1600 });
  });

  it('never enlarges a smaller photo', () => {
    expect(reducedSize(800, 600, 1600)).toEqual({ width: 800, height: 600 });
  });
});

describe('reducePhoto', () => {
  it('reduces a photo to 1600 pixels and compresses it as WebP at 0.8', async () => {
    const { codec, encoded, closed } = fakeCodec(4000, 3000);

    const photo = await reducePhoto(new Blob(['jpeg']), 1600, 0.8, codec);

    expect(photo.type).toBe('image/webp');
    expect(photo.blob.type).toBe('image/webp');
    expect([photo.width, photo.height]).toEqual([1600, 1200]);
    expect(encoded).toEqual([{ width: 1600, height: 1200, type: 'image/webp', quality: 0.8 }]);
    expect(closed()).toBe(1);
  });

  it('compresses as JPEG when the browser does not encode WebP', async () => {
    const { codec, encoded } = fakeCodec(2000, 1000, false);

    const photo = await reducePhoto(new Blob(['heic']), 1600, 0.8, codec);

    expect(photo.type).toBe('image/jpeg');
    expect(encoded.map((encoding) => encoding.type)).toEqual(['image/webp', 'image/jpeg']);
    expect(encoded[1]).toEqual({ width: 1600, height: 800, type: 'image/jpeg', quality: 0.8 });
  });

  it('says that a file the browser cannot decode is no photo', async () => {
    const codec: PhotoCodec = {
      decode: () => Promise.reject(new DOMException('The source image could not be decoded.')),
      encode: () => Promise.resolve(null),
    };

    await expect(reducePhoto(new Blob(['texte']), 1600, 0.8, codec)).rejects.toBeInstanceOf(UnreadablePhotoError);
  });
});
