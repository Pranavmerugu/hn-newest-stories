import { Pipe, PipeTransform } from '@angular/core';

const pluralRules = new Intl.PluralRules('en');

/** `count | plural: 'comment'` → "1 comment" / "57 comments" / "0 comments". */
@Pipe({ name: 'plural' })
export class PluralPipe implements PipeTransform {
  transform(count: number, singular: string, plural = `${singular}s`): string {
    return `${count} ${pluralRules.select(count) === 'one' ? singular : plural}`;
  }
}
