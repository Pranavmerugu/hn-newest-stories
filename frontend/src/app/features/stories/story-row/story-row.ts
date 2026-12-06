import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Story } from '../../../core/models/story.model';

/**
 * One story: headline linking to the article, or to the HN discussion (with a "Discussion" badge)
 * when the story has no URL. Clicking the author applies the author filter.
 */
@Component({
  selector: 'app-story-row',
  templateUrl: './story-row.html',
  styleUrl: './story-row.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StoryRow {
  readonly story = input.required<Story>();
  readonly rank = input.required<number>();

  readonly authorSelected = output<string>();
}
