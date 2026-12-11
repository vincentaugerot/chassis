import { ChangeDetectionStrategy, Component, computed, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { CHASSIS_FILES_CONFIG, fileUrl, thumbnailUrl } from './config';

/**
 * A photo stored by the API: its thumbnail of 320 pixels in a list, then the photo itself in a dialog when the
 * person opens it, closed by « Fermer » or Échap. Both come from /api/files, on the same origin, behind the rights of the module that owns the photo.
 */
@Component({
  selector: 'chassis-photo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <button
      type="button"
      class="block overflow-hidden rounded-md border border-border bg-muted focus-visible:outline-2 focus-visible:outline-ring"
      [attr.aria-label]="'Agrandir : ' + alt()"
      (click)="open()"
    >
      <img class="size-full object-cover" [src]="thumbnail()" [alt]="alt()" loading="lazy" decoding="async" />
    </button>
    <dialog
      #dialog
      class="m-auto max-h-[95vh] max-w-[95vw] rounded-md bg-background p-0 backdrop:bg-black/80"
      [attr.aria-label]="alt()"
    >
      @if (opened()) {
        <img class="block max-h-[90vh] max-w-[95vw] object-contain" [src]="photo()" [alt]="alt()" />
      }
      <form method="dialog" class="flex justify-end p-2">
        <button type="submit" class="rounded-md border border-input px-3 py-1 text-sm hover:bg-accent" (click)="close()">Fermer</button>
      </form>
    </dialog>
  `,
})
export class ChassisPhoto {
  private readonly config = inject(CHASSIS_FILES_CONFIG);
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  /** The identifier of the file, as the module that owns it gives it. */
  readonly fileId = input.required<string>();
  /** What the photo shows, for the people who do not see it. */
  readonly alt = input.required<string>();

  readonly thumbnail = computed(() => thumbnailUrl(this.fileId(), this.config.route));
  readonly photo = computed(() => fileUrl(this.fileId(), this.config.route));

  /** The photo itself is loaded only once the person opens it. */
  readonly opened = signal(false);

  open(): void {
    this.opened.set(true);
    const dialog = this.dialog().nativeElement;
    if (typeof dialog.showModal === 'function') {
      dialog.showModal();
    } else {
      dialog.setAttribute('open', '');
    }
  }

  close(): void {
    const dialog = this.dialog().nativeElement;
    if (typeof dialog.close === 'function') {
      dialog.close();
    } else {
      dialog.removeAttribute('open');
    }
  }
}
