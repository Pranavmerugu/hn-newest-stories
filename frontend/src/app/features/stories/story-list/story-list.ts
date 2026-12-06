import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { Story } from '../../../core/models/story.model';
import { StoryRow } from '../story-row/story-row';

@Component({
  selector: 'app-story-list',
  imports: [StoryRow],
  template: `
    <!-- role="list" keeps list semantics in Safari, which drops them when list-style is none. -->
    <ol class="story-list" role="list" [attr.start]="firstRank()">
      @for (story of stories(); track story.id; let i = $index) {
        <li><app-story-row [story]="story" [rank]="firstRank() + i" (authorSelected)="authorSelected.emit($event)" /></li>
      }
    </ol>
  `,
  styles: `
    .story-list {
      margin: 0;
      padding: 0;
      list-style: none;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StoryList {
  readonly stories = input.required<Story[]>();
  /** Rank of the first story on this page, e.g. 21 on page 2 with 20 per page. */
  readonly firstRank = input.required<number>();

  readonly authorSelected = output<string>();
}
