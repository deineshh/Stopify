import { Pipe, PipeTransform } from '@angular/core';

const MINUTE = 60_000;
const HOUR = 60 * MINUTE;
const DAY = 24 * HOUR;
const WEEK = 7 * DAY;

/** How long ago something was, short: "now", "5 min", "3 hr", "2 days", "1 week". */
@Pipe({ name: 'timeAgo' })
export class TimeAgoPipe implements PipeTransform {
  transform(time: number, now: number): string {
    const ago = now - time;
    if (ago < MINUTE) {
      return 'now';
    }
    if (ago < HOUR) {
      return `${Math.floor(ago / MINUTE)} min`;
    }
    if (ago < DAY) {
      return `${Math.floor(ago / HOUR)} hr`;
    }
    return ago < WEEK ? plural(Math.floor(ago / DAY), 'day') : plural(Math.floor(ago / WEEK), 'week');
  }
}

function plural(count: number, unit: string): string {
  return `${count} ${unit}${count === 1 ? '' : 's'}`;
}
