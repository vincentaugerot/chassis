# @vincentaugerot/chassis-files

Photos in an Angular application. `<chassis-photo-upload>` lets a person choose or take a photo, reduces it in the browser to 1,600 pixels on its longest side, compresses it as WebP (JPEG when the browser does not encode WebP), without its metadata, and sends it to an endpoint of the API, attempted again when the network or the server fails. `<chassis-photo>` shows its thumbnail and opens the photo in a dialog.

```html
<chassis-photo-upload [url]="'/api/machines/' + id + '/photos'" (uploaded)="reload()" />

@for (photo of photos(); track photo.fileId) {
  <chassis-photo [fileId]="photo.fileId" [alt]="photo.caption" />
}
```

The API serves a file under `/api/files/{id}` and its thumbnail under `/api/files/{id}/thumbnail`. The route, the size, the quality and the new attempts are those of `DEFAULT_CHASSIS_FILES_CONFIG` unless the application provides `CHASSIS_FILES_CONFIG`. The texts shown are in French; the classes are those of Tailwind CSS, on the variables of a theme in the style of shadcn/ui.

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
