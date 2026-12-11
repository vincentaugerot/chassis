import { InjectionToken } from '@angular/core';

/** A photo ready to send: smaller than the file chosen, and without its metadata, the GPS position of a phone included. */
export interface ReducedPhoto {
  blob: Blob;
  width: number;
  height: number;
  type: 'image/webp' | 'image/jpeg';
}

/** An image decoded by the browser, the right way up. */
export interface DecodedImage {
  width: number;
  height: number;
  source: CanvasImageSource;
  close(): void;
}

/** How the browser decodes and encodes an image: replaced in the tests, which have no canvas. */
export interface PhotoCodec {
  decode(file: Blob): Promise<DecodedImage>;
  encode(image: DecodedImage, width: number, height: number, type: string, quality: number): Promise<Blob | null>;
}

/** The photo cannot be read by the browser: not an image, or a format that it does not decode. */
export class UnreadablePhotoError extends Error {
  constructor() {
    super("Cette image n'a pas pu être lue. Choisissez une photo JPEG, PNG, WebP ou HEIC.");
  }
}

/**
 * The size of the photo whose longest side is maxSide at most, its proportions kept, never enlarged.
 */
export function reducedSize(width: number, height: number, maxSide: number): { width: number; height: number } {
  const longest = Math.max(width, height);
  if (longest <= maxSide) {
    return { width, height };
  }
  const scale = maxSide / longest;
  return { width: Math.max(1, Math.round(width * scale)), height: Math.max(1, Math.round(height * scale)) };
}

/**
 * Reduces the photo to maxSide pixels on its longest side and compresses it, as WebP when the browser encodes it, as JPEG otherwise:
 * what a technician on a building site in 4G sends. The browser decodes what it can show, the HEIC of an
 * iPhone in Safari included, and the canvas keeps the pixels only, never the EXIF.
 */
export async function reducePhoto(file: Blob, maxSide: number, quality: number, codec: PhotoCodec): Promise<ReducedPhoto> {
  let image: DecodedImage;
  try {
    image = await codec.decode(file);
  } catch {
    throw new UnreadablePhotoError();
  }
  try {
    const size = reducedSize(image.width, image.height, maxSide);
    const webp = await codec.encode(image, size.width, size.height, 'image/webp', quality);
    if (webp?.type === 'image/webp') {
      return { blob: webp, ...size, type: 'image/webp' };
    }
    // A browser that does not encode WebP, such as Safari before version 17, gives a PNG instead: JPEG then.
    const jpeg = await codec.encode(image, size.width, size.height, 'image/jpeg', quality);
    if (!jpeg) {
      throw new UnreadablePhotoError();
    }
    return { blob: jpeg, ...size, type: 'image/jpeg' };
  } finally {
    image.close();
  }
}

/** The codec of the browser: createImageBitmap, which applies the orientation of the EXIF, then a canvas. */
export const BROWSER_PHOTO_CODEC: PhotoCodec = {
  async decode(file) {
    const bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' });
    return { width: bitmap.width, height: bitmap.height, source: bitmap, close: () => bitmap.close() };
  },
  encode(image, width, height, type, quality) {
    const canvas = document.createElement('canvas');
    canvas.width = width;
    canvas.height = height;
    const context = canvas.getContext('2d');
    if (!context) {
      return Promise.resolve(null);
    }
    context.imageSmoothingQuality = 'high';
    context.drawImage(image.source, 0, 0, width, height);
    return new Promise((resolve) => canvas.toBlob(resolve, type, quality));
  },
};

export const PHOTO_CODEC = new InjectionToken<PhotoCodec>('PHOTO_CODEC', {
  providedIn: 'root',
  factory: () => BROWSER_PHOTO_CODEC,
});
