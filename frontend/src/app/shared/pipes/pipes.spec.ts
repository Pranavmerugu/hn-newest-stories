import { PluralPipe } from './plural.pipe';
import { RelativeTimePipe } from './relative-time.pipe';

describe('RelativeTimePipe', () => {
  const now = new Date('2026-12-06T12:00:00Z');
  const pipe = new RelativeTimePipe();
  const ago = (seconds: number) => new Date(now.getTime() - seconds * 1000).toISOString();

  it.each([
    [10, 'now'],
    [60, '1 minute ago'],
    [5 * 60, '5 minutes ago'],
    [3 * 3600, '3 hours ago'],
    [86_400, 'yesterday'],
    [3 * 86_400, '3 days ago'],
  ])('formats %i seconds ago as "%s"', (seconds, expected) => {
    expect(pipe.transform(ago(seconds), now)).toBe(expected);
  });
});

describe('PluralPipe', () => {
  const pipe = new PluralPipe();

  it.each([
    [0, '0 comments'],
    [1, '1 comment'],
    [57, '57 comments'],
  ])('%i -> "%s"', (count, expected) => {
    expect(pipe.transform(count, 'comment')).toBe(expected);
  });

  it('accepts an irregular plural', () => {
    expect(pipe.transform(2, 'reply', 'replies')).toBe('2 replies');
  });
});
