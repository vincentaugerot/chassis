import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { CHASSIS_FILES_CONFIG } from './config';
import { PHOTO_CODEC, reducePhoto, ReducedPhoto, UnreadablePhotoError } from './photo-reduction';
import { PhotoUploader } from './photo-uploader';

/** Where the sending of a photo is. */
export type PhotoUploadState = 'idle' | 'reducing' | 'sending' | 'failed';

/** The message of a refusal of the server, the first error of its field in a ProblemDetails, or null. */
export function refusalOf(error: unknown, field: string): string | null {
  if (!(error instanceof HttpErrorResponse) || error.status < 400 || error.status >= 500) {
    return null;
  }
  const errors = (error.error as { errors?: Record<string, string[]> } | null)?.errors;
  const messages = errors?.[field] ?? Object.values(errors ?? {})[0];
  return messages?.[0] ?? null;
}

/**
 * The button that adds a photo: the person chooses a photo or takes one, the browser reduces it to 1,600 pixels
 * and compresses it, then sends it to url, the endpoint of the module that owns it, under field, with new attempts when the network
 * fails. uploaded gives what the endpoint answers, such as the file attached. A photo refused by the server says why, in its words; a
 * sending that failed for good offers « Réessayer », which sends the same reduced photo again.
 */
@Component({
  selector: 'chassis-photo-upload',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-col gap-2">
      <label
        class="inline-flex w-fit cursor-pointer items-center gap-2 rounded-md border border-input bg-background px-3 py-2 text-sm font-medium shadow-xs hover:bg-accent has-[:disabled]:cursor-not-allowed has-[:disabled]:opacity-50"
      >
        <input
          class="sr-only"
          type="file"
          accept="image/*"
          [disabled]="busy()"
          (change)="choose($event)"
          data-testid="photo-input"
        />
        {{ label() }}
      </label>
      @if (status(); as text) {
        <p class="text-sm text-muted-foreground" role="status" aria-live="polite">{{ text }}</p>
      }
      @if (error(); as message) {
        <p class="text-sm text-destructive" role="alert">{{ message }}</p>
        @if (canRetry()) {
          <button
            type="button"
            class="w-fit rounded-md border border-input px-3 py-1 text-sm hover:bg-accent"
            (click)="sendAgain()"
          >
            Réessayer
          </button>
        }
      }
    </div>
  `,
})
export class ChassisPhotoUpload {
  private readonly uploader = inject(PhotoUploader);
  private readonly codec = inject(PHOTO_CODEC);
  private readonly config = inject(CHASSIS_FILES_CONFIG);

  /** The endpoint of the module that receives the photo, such as /api/fleet/machines/{id}/photos. */
  readonly url = input.required<string>();
  /** The field of the form that the endpoint reads. */
  readonly field = input('file');
  readonly label = input('Ajouter une photo');

  /** What the endpoint answered, once the photo is sent. */
  readonly uploaded = output<unknown>();

  readonly state = signal<PhotoUploadState>('idle');
  readonly attempt = signal(0);
  readonly error = signal<string | null>(null);
  readonly canRetry = signal(false);
  readonly busy = computed(() => this.state() === 'reducing' || this.state() === 'sending');
  readonly status = computed(() => {
    switch (this.state()) {
      case 'reducing':
        return 'Préparation de la photo…';
      case 'sending':
        return this.attempt() > 0 ? `Nouvel essai d'envoi (${this.attempt()} sur ${this.config.retries})…` : 'Envoi de la photo…';
      default:
        return null;
    }
  });

  private reduced: ReducedPhoto | null = null;

  async choose(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) {
      return;
    }
    this.error.set(null);
    this.canRetry.set(false);
    this.state.set('reducing');
    try {
      this.reduced = await reducePhoto(file, this.config.maxSide, this.config.quality, this.codec);
    } catch (error) {
      this.fail(error instanceof UnreadablePhotoError ? error.message : "Cette image n'a pas pu être préparée.", false);
      return;
    }
    this.send();
  }

  /** Sends the same reduced photo again, after a sending that failed for good. */
  sendAgain(): void {
    if (this.reduced) {
      this.send();
    }
  }

  private send(): void {
    const photo = this.reduced!;
    this.error.set(null);
    this.canRetry.set(false);
    this.attempt.set(0);
    this.state.set('sending');
    this.uploader.upload<unknown>(this.url(), photo, this.field(), (attempt) => this.attempt.set(attempt)).subscribe({
      next: (response) => {
        this.reduced = null;
        this.state.set('idle');
        this.uploaded.emit(response);
      },
      error: (error: unknown) => {
        const refusal = refusalOf(error, this.field());
        this.fail(refusal ?? "L'envoi de la photo a échoué. Vérifiez la connexion, puis réessayez.", refusal === null);
      },
    });
  }

  private fail(message: string, canRetry: boolean): void {
    this.state.set('failed');
    this.error.set(message);
    this.canRetry.set(canRetry);
  }
}
