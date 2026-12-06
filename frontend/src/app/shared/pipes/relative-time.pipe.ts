import { Pipe, PipeTransform } from '@angular/core';

const UNITS: readonly { unit: Intl.RelativeTimeFormatUnit; seconds: number }[] = [
  { unit: 'year', seconds: 31_536_000 },
  { unit: 'month', seconds: 2_592_000 },
  { unit: 'day', seconds: 86_400 },
  { unit: 'hour', seconds: 3_600 },
  { unit: 'minute', seconds: 60 },
];

const formatter = new Intl.RelativeTimeFormat('en', { numeric: 'auto' });

/** "3 hours ago" from an ISO timestamp. `now` is injectable for deterministic tests. */
@Pipe({ name: 'relativeTime' })
export class RelativeTimePipe implements PipeTransform {
  transform(isoDate: string, now: Date = new Date()): string {
    const elapsedSeconds = Math.round((now.getTime() - new Date(isoDate).getTime()) / 1000);

    for (const { unit, seconds } of UNITS) {
      if (Math.abs(elapsedSeconds) >= seconds) {
        return formatter.format(-Math.floor(elapsedSeconds / seconds), unit);
      }
    }

    return formatter.format(0, 'second'); // "now"
  }
}
