import { Pipe, PipeTransform } from '@angular/core';

const UNITS = ['KB', 'MB', 'GB'] as const;

/** Formats bytes like the settings of a phone: "840 KB", "128 MB", "1.4 GB". */
@Pipe({ name: 'fileSize' })
export class FileSizePipe implements PipeTransform {
  transform(bytes: number): string {
    let size = bytes / 1000;
    let unit = 0;
    while (size >= 999.5 && unit < UNITS.length - 1) {
      size /= 1000;
      unit++;
    }
    return `${UNITS[unit] === 'GB' ? size.toFixed(1) : Math.round(size)} ${UNITS[unit]}`;
  }
}
